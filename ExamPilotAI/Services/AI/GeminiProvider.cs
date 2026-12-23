using System.Net.Http;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace ExamPilotAI.Services.AI;

internal sealed class GeminiProvider(HttpClient client, Uri endpoint, string key) : IAiProvider
{
    private readonly ConcurrentDictionary<string, AiModelLimits> limits = new(StringComparer.Ordinal);

    public AiModelLimits GetLimits(string model) => limits.GetValueOrDefault(model) ?? new();

    public async Task<IReadOnlyList<string>?> ListModelsAsync(CancellationToken cancellationToken)
    {
        var models = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var route = "models?pageSize=100";
        while (true)
        {
            using var request = AuthorizedRequest(route);
            using var response = await AiWire.SendAsync(client, request, cancellationToken).ConfigureAwait(false);
            using var json = await AiWire.ReadJsonAsync(response, cancellationToken).ConfigureAwait(false);
            var items = json.RootElement.Property("models");
            if (items.ValueKind != JsonValueKind.Array)
                throw new AiProviderException("Gemini did not return a model list.");
            foreach (var item in items.Items())
            {
                if (item.Text("name") is { } name && name.StartsWith("models/", StringComparison.Ordinal)
                    && item.Property("supportedGenerationMethods").Items()
                        .Any(method => method.ValueKind == JsonValueKind.String && method.GetString() == "generateContent"))
                {
                    var id = name["models/".Length..];
                    models.Add(id);
                    limits[id] = new(TokenLimit(item.Property("inputTokenLimit")), TokenLimit(item.Property("outputTokenLimit")));
                }
            }
            if (json.RootElement.Text("nextPageToken") is not { Length: > 0 } next)
                return AiWire.Models(models);
            if (!seen.Add(next) || seen.Count >= 20 || next.Length > 2048)
                throw new AiProviderException("Gemini returned an invalid model-list continuation.");
            route = "models?pageSize=100&pageToken=" + Uri.EscapeDataString(next);
        }
    }

    public async IAsyncEnumerable<string> StreamAsync(string model, AiGenerationRequest generation,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (model.StartsWith("models/", StringComparison.Ordinal))
            model = model["models/".Length..];
        if (model.Length == 0 || !model.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.'))
            throw new AiProviderException("Select a Gemini text model from Refresh Models.");

        var config = new Dictionary<string, object> { ["maxOutputTokens"] = generation.MaxOutputTokens };
        if (generation.JsonOutput)
            config["responseMimeType"] = "application/json";
        var body = new Dictionary<string, object>
        {
            ["contents"] = new[] { new { role = "user", parts = new[] { new { text = generation.Prompt } } } },
            ["generationConfig"] = config
        };
        if (generation.SystemInstruction is { Length: > 0 } instruction)
            body["systemInstruction"] = new { parts = new[] { new { text = instruction } } };
        using var request = AuthorizedRequest($"models/{Uri.EscapeDataString(model)}:streamGenerateContent?alt=sse", body);
        request.Headers.Accept.ParseAdd("text/event-stream");
        using var response = await AiWire.SendAsync(client, request, cancellationToken).ConfigureAwait(false);
        var finished = false;
        await foreach (var frame in AiWire.FramesAsync(response, true, cancellationToken).ConfigureAwait(false))
        {
            using var json = AiWire.Parse(frame);
            var root = json.RootElement;
            if (root.Property("error").ValueKind != JsonValueKind.Undefined)
                throw new AiProviderException("Gemini reported an error during the response. Check model access and quota.");
            if (root.Property("promptFeedback").Text("blockReason") is { Length: > 0 })
                throw new AiProviderException("Gemini blocked the request.");

            foreach (var candidate in root.Property("candidates").Items())
            {
                var reason = candidate.Text("finishReason");
                if (reason is not (null or "FINISH_REASON_UNSPECIFIED" or "STOP" or "MAX_TOKENS"))
                    throw new AiProviderException("Gemini stopped the response before returning a usable result.");
                foreach (var part in candidate.Property("content").Property("parts").Items())
                {
                    if (part.Property("thought").ValueKind != JsonValueKind.True && part.Text("text") is { Length: > 0 } text)
                        yield return text;
                }
                finished |= reason is "STOP" or "MAX_TOKENS";
            }
        }
        if (!finished)
            throw new AiProviderException("The Gemini stream ended before completion.", streamingIssue: true);
    }

    private HttpRequestMessage AuthorizedRequest(string route, object? body = null)
    {
        var request = AiWire.Request(endpoint, route, body);
        request.Headers.Add("x-goog-api-key", key);
        return request;
    }

    private static int? TokenLimit(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var limit) && limit > 0 ? limit : null;
}
