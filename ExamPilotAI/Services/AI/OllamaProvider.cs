using System.Net.Http;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace ExamPilotAI.Services.AI;

internal sealed class OllamaProvider(HttpClient client, Uri endpoint) : IAiProvider
{
    private readonly ConcurrentDictionary<string, AiModelLimits> limits = new(StringComparer.Ordinal);

    public AiModelLimits GetLimits(string model) => limits.GetValueOrDefault(model) ?? new();

    public async Task<IReadOnlyList<string>?> ListModelsAsync(CancellationToken cancellationToken)
    {
        using var request = AiWire.Request(endpoint, "api/tags");
        using var response = await AiWire.SendAsync(client, request, cancellationToken).ConfigureAwait(false);
        using var json = await AiWire.ReadJsonAsync(response, cancellationToken).ConfigureAwait(false);
        var models = json.RootElement.Property("models");
        if (models.ValueKind != JsonValueKind.Array)
            throw new AiProviderException("The endpoint did not return an Ollama model list.");

        return AiWire.Models(models.Items().Where(item => !IsRemote(item))
            .Select(item => item.Text("name") ?? item.Text("model"))
            .Where(name => name is not null && !IsCloudName(name)));
    }

    public async IAsyncEnumerable<string> StreamAsync(string model, AiGenerationRequest generation,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (IsCloudName(model))
            throw new AiProviderException("Choose an installed local Ollama model.");

        // Check the model again before generation in case an installed alias has changed.
        using var showRequest = AiWire.Request(endpoint, "api/show", new { model });
        using var showResponse = await AiWire.SendAsync(client, showRequest, cancellationToken).ConfigureAwait(false);
        using var show = await AiWire.ReadJsonAsync(showResponse, cancellationToken).ConfigureAwait(false);
        if (show.RootElement.ValueKind != JsonValueKind.Object || IsRemote(show.RootElement))
            throw new AiProviderException("The selected Ollama model is not a local model.");
        var capabilities = show.RootElement.Property("capabilities").Items()
            .Where(value => value.ValueKind == JsonValueKind.String).Select(value => value.GetString()).ToArray();
        if (capabilities.Length > 0 && !capabilities.Contains("completion"))
            throw new AiProviderException("The selected Ollama model does not support text generation.");

        var info = show.RootElement.Property("model_info");
        var architecture = info.Text("general.architecture");
        var length = architecture is not null ? info.Property(architecture + ".context_length") : default;
        var limit = length.ValueKind == JsonValueKind.Number && length.TryGetInt32(out var context) && context > 0
            ? context : (int?)null;
        limits[model] = new(limit);
        var options = new Dictionary<string, object> { ["num_predict"] = generation.MaxOutputTokens, ["temperature"] = 0.1 };
        if (generation.ContextTokens is int contextTokens)
            options["num_ctx"] = Math.Min(contextTokens, limit ?? contextTokens);
        var body = new Dictionary<string, object>
        {
            ["model"] = model,
            ["messages"] = generation.ChatMessages(),
            ["stream"] = true,
            ["options"] = options
        };
        if (capabilities.Contains("thinking"))
            body["think"] = false;
        if (generation.JsonOutput)
            body["format"] = "json";
        using var request = AiWire.Request(endpoint, "api/chat", body);
        using var response = await AiWire.SendAsync(client, request, cancellationToken).ConfigureAwait(false);
        await foreach (var frame in AiWire.FramesAsync(response, false, cancellationToken).ConfigureAwait(false))
        {
            using var json = AiWire.Parse(frame);
            var root = json.RootElement;
            if (root.Property("error").ValueKind != JsonValueKind.Undefined || IsRemote(root))
                throw new AiProviderException("Ollama interrupted the response. Check that the local model is usable.");
            if (root.Property("message").Text("content") is { Length: > 0 } text)
                yield return text;
            if (root.Property("done").ValueKind == JsonValueKind.True)
                yield break;
        }
        throw new AiProviderException("The Ollama stream ended before completion.", streamingIssue: true);
    }

    private static bool IsRemote(JsonElement item) =>
        !string.IsNullOrWhiteSpace(item.Text("remote_host")) || !string.IsNullOrWhiteSpace(item.Text("remote_model"));

    private static bool IsCloudName(string name) =>
        name.EndsWith("-cloud", StringComparison.OrdinalIgnoreCase) ||
        name.Contains(":cloud", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("-cloud:", StringComparison.OrdinalIgnoreCase);
}
