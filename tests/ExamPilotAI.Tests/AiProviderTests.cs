using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using ExamPilotAI.Services.AI;
using Xunit;

namespace ExamPilotAI.Tests;

public sealed class AiProviderTests
{
    [Fact]
    public async Task OllamaListsLocalModelsAndStreamsOnlyTheExplicitSelection()
    {
        using var client = Client(async request =>
        {
            var route = request.RequestUri!.PathAndQuery;
            return route switch
            {
                "/api/tags" => Json("""{"models":[{"name":"tiny:latest"},{"name":"remote:latest","remote_host":"https://example.test"},{"name":"other:cloud"}]}"""),
                "/api/show" => Json("""{"capabilities":["completion"]}"""),
                "/api/chat" => await OllamaChat(request),
                _ => throw new InvalidOperationException("Unexpected mocked Ollama route.")
            };
        });
        var provider = MakeProvider(client, AiProviderKind.Ollama);
        var cancellation = TestContext.Current.CancellationToken;
        Assert.Equal(["tiny:latest"], await provider.ListModelsAsync(cancellation));
        var result = await AiConnectionValidator.ValidateAsync(provider, "tiny:latest", false, cancellation);
        Assert.Null(result.Error);
        Assert.Equal("Not required", result.Report.Authentication);
        Assert.Equal("Verified", result.Report.Streaming);
    }

    [Fact]
    public async Task OpenAiUsesBearerHeaderAndValidatesStreamFraming()
    {
        using var client = Client(async request =>
        {
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("test-credential", request.Headers.Authorization?.Parameter);
            Assert.Equal("api.openai.com", request.RequestUri!.Host);
            if (request.RequestUri.AbsolutePath == "/v1/models")
                return Json("""{"data":[{"id":"test-chat"}]}""");
            Assert.Equal("/v1/chat/completions", request.RequestUri.AbsolutePath);
            var body = await request.Content!.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.Contains("max_completion_tokens", body);
            Assert.Contains("json_object", body);
            return StreamResponse("text/event-stream",
                ": heartbeat\r\n\r\ndata: {\"choices\":[\r\ndata: {\"delta\":{\"content\":\"OK\"}}]}\r\n\r\ndata: [DONE]\r\n\r\n");
        });
        var provider = MakeProvider(client, AiProviderKind.OpenAI, "test-credential");
        var cancellation = TestContext.Current.CancellationToken;
        Assert.Equal(["test-chat"], await provider.ListModelsAsync(cancellation));
        Assert.Equal("OK", await CollectAsync(provider, "test-chat", new("Return JSON", JsonOutput: true), cancellation));
    }

    [Fact]
    public async Task GeminiFiltersAndPaginatesModelsAndIgnoresThoughtChunks()
    {
        using var client = Client(request =>
        {
            Assert.Equal("test-credential", Assert.Single(request.Headers.GetValues("x-goog-api-key")));
            Assert.DoesNotContain("test-credential", request.RequestUri!.AbsoluteUri);
            return Task.FromResult(request.RequestUri.PathAndQuery switch
            {
                "/v1beta/models?pageSize=100" => Json("""{"models":[{"name":"models/embed","supportedGenerationMethods":["embedContent"]}],"nextPageToken":"next"}"""),
                "/v1beta/models?pageSize=100&pageToken=next" => Json("""{"models":[{"name":"models/test-gem","supportedGenerationMethods":["generateContent"]}]}"""),
                "/v1beta/models/test-gem:streamGenerateContent?alt=sse" => StreamResponse("text/event-stream",
                    "data: {\"candidates\":[{\"content\":{\"parts\":[{\"thought\":true,\"text\":\"hidden\"},{\"text\":\"OK\"}]},\"finishReason\":\"STOP\"}]}\n\n"),
                _ => throw new InvalidOperationException("Unexpected mocked Gemini route.")
            });
        });
        var provider = MakeProvider(client, AiProviderKind.Gemini, "test-credential");
        var cancellation = TestContext.Current.CancellationToken;
        Assert.Equal(["test-gem"], await provider.ListModelsAsync(cancellation));
        Assert.Equal("OK", await CollectAsync(provider, "test-gem", new("Reply"), cancellation));
    }

    [Fact]
    public async Task CustomCanValidateManualModelWithoutDiscoveryButRejectsNonStreamingResponses()
    {
        var streaming = true;
        using var client = Client(request => Task.FromResult(request.RequestUri!.AbsolutePath switch
        {
            "/v1/models" => new HttpResponseMessage(HttpStatusCode.NotFound),
            "/v1/chat/completions" when streaming => StreamResponse("text/event-stream",
                "data: {\"choices\":[{\"delta\":{\"content\":\"OK\"},\"finish_reason\":\"stop\"}]}\n\n"),
            "/v1/chat/completions" => Json("""{"choices":[{"message":{"content":"OK"}}]}"""),
            _ => throw new InvalidOperationException("Unexpected mocked custom route.")
        }));
        var provider = MakeProvider(client, AiProviderKind.Custom);
        var cancellation = TestContext.Current.CancellationToken;
        var success = await AiConnectionValidator.ValidateAsync(provider, "manual", false, cancellation);
        Assert.Null(success.Error);
        Assert.Equal("Validated", success.Report.Model);
        streaming = false;
        var failed = await AiConnectionValidator.ValidateAsync(provider, "manual", false, cancellation);
        Assert.NotNull(failed.Error);
        Assert.Equal("Failed", failed.Report.Streaming);
    }

    [Fact]
    public async Task AuthorizationErrorsDoNotExposeProviderResponseBodies()
    {
        using var client = Client(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent("mock echoed credential")
        }));
        var provider = MakeProvider(client, AiProviderKind.OpenAI, "test-credential");
        var failure = await AiConnectionValidator.ValidateAsync(provider, "test-model", true, TestContext.Current.CancellationToken);
        Assert.Equal("Rejected", failure.Report.Authentication);
        Assert.DoesNotContain("credential", failure.Error);
        Assert.DoesNotContain("test-credential", failure.Report.ToCopyText());
    }

    [Fact]
    public async Task SessionDisposeCancelsInFlightStream()
    {
        using var session = new AiSession(new WaitingProvider(), AiProviderOption.All[0], "test-model");
        var token = TestContext.Current.CancellationToken;
        await using var stream = session.StreamAsync(new("Test"), token).GetAsyncEnumerator(token);
        Assert.True(await stream.MoveNextAsync());
        Assert.Equal("first", stream.Current);
        var pending = stream.MoveNextAsync().AsTask();
        session.Dispose();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(TimeSpan.FromSeconds(3), token));
    }

    private static async Task<HttpResponseMessage> OllamaChat(HttpRequestMessage request)
    {
        var body = await request.Content!.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("tiny:latest", body);
        return StreamResponse("application/x-ndjson", "{\"message\":{\"content\":\"OK\"},\"done\":false}\n{\"done\":true}\n");
    }

    private static async Task<string> CollectAsync(
        IAiProvider provider, string model, AiGenerationRequest request, CancellationToken cancellationToken)
    {
        var result = new StringBuilder();
        await foreach (var chunk in provider.StreamAsync(model, request, cancellationToken))
            result.Append(chunk);
        return result.ToString();
    }

    private static IAiProvider MakeProvider(HttpClient client, AiProviderKind kind, string? key = null)
    {
        var option = AiProviderOption.All.Single(item => item.Kind == kind);
        var endpoint = AiProviderFactory.NormalizeEndpoint(option,
            kind == AiProviderKind.Custom ? "http://localhost:8000/v1" : option.DefaultEndpoint);
        return new AiProviderFactory(client).Create(option, endpoint, key);
    }

    internal static HttpClient Client(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) => new(new Handler(send));
    internal static HttpResponseMessage Json(string body) => StreamResponse("application/json", body);
    internal static HttpResponseMessage StreamResponse(string contentType, string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, contentType) };

    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            send(request).WaitAsync(cancellationToken);
    }

    private sealed class WaitingProvider : IAiProvider
    {
        public Task<IReadOnlyList<string>?> ListModelsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>?>(["test-model"]);

        public async IAsyncEnumerable<string> StreamAsync(string model, AiGenerationRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            yield return "first";
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }
    }
}
