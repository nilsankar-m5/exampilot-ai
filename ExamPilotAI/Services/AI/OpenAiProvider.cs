using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace ExamPilotAI.Services.AI;

internal sealed class OpenAiProvider(HttpClient client, Uri endpoint, string? key, bool custom) : IAiProvider
{
    public async Task<IReadOnlyList<string>?> ListModelsAsync(CancellationToken cancellationToken)
    {
        using var request = AuthorizedRequest("models");
        try
        {
            using var response = await AiWire.SendAsync(client, request, cancellationToken).ConfigureAwait(false);
            using var json = await AiWire.ReadJsonAsync(response, cancellationToken).ConfigureAwait(false);
            var list = json.RootElement.Property("data");
            if (list.ValueKind != JsonValueKind.Array)
                throw new AiProviderException("The endpoint did not return an OpenAI-compatible model list.");
            return AiWire.Models(list.Items().Select(item => item.Text("id")));
        }
        catch (AiProviderException ex) when (custom && ex.StatusCode is
            HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented)
        {
            return null;
        }
    }

    public async IAsyncEnumerable<string> StreamAsync(string model, AiGenerationRequest generation,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var body = new Dictionary<string, object>
        {
            ["model"] = model,
            ["messages"] = new[] { new { role = "user", content = generation.Prompt } },
            ["stream"] = true,
            [custom ? "max_tokens" : "max_completion_tokens"] = generation.MaxOutputTokens
        };
        if (generation.JsonOutput)
            body["response_format"] = new { type = "json_object" };
        using var request = AuthorizedRequest("chat/completions", body);
        request.Headers.Accept.ParseAdd("text/event-stream");
        using var response = await AiWire.SendAsync(client, request, cancellationToken).ConfigureAwait(false);
        var finished = false;
        await foreach (var frame in AiWire.FramesAsync(response, true, cancellationToken).ConfigureAwait(false))
        {
            if (frame.Trim() == "[DONE]")
                yield break;

            using var json = AiWire.Parse(frame);
            var root = json.RootElement;
            if (root.Property("error").ValueKind != JsonValueKind.Undefined)
                throw new AiProviderException("The provider reported an error during the response. Check model access and quota.");

            foreach (var choice in root.Property("choices").Items())
            {
                var delta = choice.Property("delta");
                if (choice.Text("finish_reason") == "content_filter" || delta.Text("refusal") is { Length: > 0 })
                    throw new AiProviderException("The provider declined to generate a response.");
                if (delta.Text("content") is { Length: > 0 } text)
                    yield return text;
                finished |= choice.Text("finish_reason") is "stop" or "length";
            }
        }
        if (!custom || !finished)
            throw new AiProviderException("The provider stream ended before completion.", streamingIssue: true);
    }

    private HttpRequestMessage AuthorizedRequest(string route, object? body = null)
    {
        var request = AiWire.Request(endpoint, route, body);
        if (!string.IsNullOrEmpty(key))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        return request;
    }
}
