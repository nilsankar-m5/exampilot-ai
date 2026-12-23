using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace ExamPilotAI.Services.AI;

internal static class AiWire
{
    private const int MaxFrame = 1_048_576;

    internal static HttpRequestMessage Request(Uri endpoint, string route, object? body = null) =>
        new(body is null ? HttpMethod.Get : HttpMethod.Post, new Uri(endpoint, route))
        {
            Content = body is null ? null : JsonContent.Create(body)
        };

    internal static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        if (response.IsSuccessStatusCode)
            return response;
        var status = response.StatusCode;
        response.Dispose();
        throw new AiProviderException(status switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "Access denied. Check the API key and its permissions.",
            HttpStatusCode.NotFound => "The API route or model was not found. Check the base URL and model selection.",
            HttpStatusCode.TooManyRequests => "The provider rate-limited the request. Check quota or try again later.",
            HttpStatusCode.PaymentRequired => "The provider requires available billing or credits.",
            HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity =>
                "The provider rejected the request. Check that the model supports the selected API and streaming.",
            >= HttpStatusCode.MultipleChoices and < HttpStatusCode.BadRequest =>
                "The endpoint redirected the request. Enter the final API base URL directly.",
            _ => $"The provider returned HTTP {(int)status}. Check the service and try again."
        }, status);
    }

    internal static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await response.Content.LoadIntoBufferAsync(2 * MaxFrame, cancellationToken).ConfigureAwait(false);
        return Parse(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
    }

    internal static JsonDocument Parse(string payload)
    {
        try { return JsonDocument.Parse(payload, new JsonDocumentOptions { MaxDepth = 32 }); }
        catch (JsonException) { throw new AiProviderException("The endpoint returned invalid JSON. Check that it implements the selected API."); }
    }

    internal static JsonElement Property(this JsonElement item, string name) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out var value) ? value : default;

    internal static string? Text(this JsonElement item, string name) =>
        item.Property(name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;

    internal static IEnumerable<JsonElement> Items(this JsonElement item) =>
        item.ValueKind == JsonValueKind.Array ? item.EnumerateArray() : [];

    internal static IReadOnlyList<string> Models(IEnumerable<string?> ids) =>
        ids.Where(id => !string.IsNullOrWhiteSpace(id) && id.Length <= 200 && !id.Any(char.IsControl))
            .Select(id => id!).Distinct(StringComparer.Ordinal).Order(StringComparer.OrdinalIgnoreCase).ToArray();

    internal static async IAsyncEnumerable<string> FramesAsync(
        HttpResponseMessage response, bool sse, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var expected = sse ? "text/event-stream" : "application/x-ndjson";
        if (!string.Equals(response.Content.Headers.ContentType?.MediaType, expected, StringComparison.OrdinalIgnoreCase))
            throw new AiProviderException("The endpoint did not return the required streaming format.", streamingIssue: true);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var reader = new StreamReader(stream);
        var data = new StringBuilder();
        await foreach (var line in ReadLinesAsync(reader, cancellationToken).ConfigureAwait(false))
        {
            if (!sse)
            {
                if (!string.IsNullOrWhiteSpace(line))
                    yield return line;
                continue;
            }

            if (line.Length == 0 && data.Length > 0)
            {
                yield return data.ToString();
                data.Clear();
            }
            else if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                if (data.Length + line.Length > MaxFrame)
                    throw new AiProviderException("The provider sent a stream event larger than the supported limit.", streamingIssue: true);
                if (data.Length > 0)
                    data.Append('\n');
                var start = line.Length > 5 && line[5] == ' ' ? 6 : 5;
                data.Append(line.AsSpan(start));
            }
        }
        if (data.Length > 0)
            yield return data.ToString();
    }

    private static async IAsyncEnumerable<string> ReadLinesAsync(
        StreamReader reader, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var buffer = new char[4096];
        var line = new StringBuilder();
        long total = 0;
        var previousWasCr = false;
        int count;
        while ((count = await reader.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false)) > 0)
        {
            total += count;
            if (total > 8L * MaxFrame)
                throw new AiProviderException("The streaming response exceeded the supported size.", streamingIssue: true);
            for (var i = 0; i < count; i++)
            {
                var character = buffer[i];
                if (character == '\n' && previousWasCr)
                {
                    previousWasCr = false;
                    continue;
                }
                previousWasCr = character == '\r';
                if (character is '\r' or '\n')
                {
                    yield return line.ToString();
                    line.Clear();
                }
                else
                {
                    if (line.Length == MaxFrame)
                        throw new AiProviderException("The provider sent a stream line larger than the supported limit.", streamingIssue: true);
                    line.Append(character);
                }
            }
        }
        if (line.Length > 0)
            yield return line.ToString();
    }
}
