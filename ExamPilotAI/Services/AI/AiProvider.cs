using System.Net;
using System.Net.Http;

namespace ExamPilotAI.Services.AI;

public enum AiProviderKind { Ollama, OpenAI, Gemini, Custom }

public sealed record AiProviderOption(AiProviderKind Kind, string Name, string DefaultEndpoint)
{
    public static IReadOnlyList<AiProviderOption> All { get; } = Array.AsReadOnly<AiProviderOption>(
    [
        new(AiProviderKind.Ollama, "Ollama", "http://localhost:11434"),
        new(AiProviderKind.OpenAI, "OpenAI", "https://api.openai.com/v1"),
        new(AiProviderKind.Gemini, "Google Gemini", "https://generativelanguage.googleapis.com/v1beta"),
        new(AiProviderKind.Custom, "Custom OpenAI-compatible API", "")
    ]);

    public bool EditableEndpoint => Kind is AiProviderKind.Ollama or AiProviderKind.Custom;
    public bool UsesKey => Kind != AiProviderKind.Ollama;
    public bool RequiresKey => Kind is AiProviderKind.OpenAI or AiProviderKind.Gemini;
}

public sealed record AiGenerationRequest(string Prompt, int MaxOutputTokens = 512, bool JsonOutput = false,
    string? SystemInstruction = null, int? ContextTokens = null)
{
    internal object[] ChatMessages() => SystemInstruction is { Length: > 0 } instruction
        ? [new { role = "system", content = instruction }, new { role = "user", content = Prompt }]
        : [new { role = "user", content = Prompt }];
}

public sealed record AiModelLimits(int? ContextTokens = null, int? OutputTokens = null);

public interface IAiProvider
{
    // A null list means this endpoint does not implement model discovery.
    Task<IReadOnlyList<string>?> ListModelsAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<string> StreamAsync(string model, AiGenerationRequest request, CancellationToken cancellationToken);
    AiModelLimits GetLimits(string model) => new();
}

public sealed class AiProviderException(
    string message, HttpStatusCode? statusCode = null, bool streamingIssue = false) : Exception(message)
{
    public HttpStatusCode? StatusCode { get; } = statusCode;
    public bool StreamingIssue { get; } = streamingIssue;
}

public sealed class AiProviderFactory
{
    private static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
        ConnectTimeout = TimeSpan.FromSeconds(10),
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    });

    private readonly HttpClient client;

    public AiProviderFactory() : this(Client) { }

    internal AiProviderFactory(HttpClient client) => this.client = client;

    public static Uri NormalizeEndpoint(AiProviderOption option, string endpoint)
    {
        if (!Uri.TryCreate((option.EditableEndpoint ? endpoint : option.DefaultEndpoint).Trim(),
                UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https") || uri.Host.Length == 0 ||
            uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0)
            throw new AiProviderException("Enter an HTTP or HTTPS API base URL without credentials, query parameters, or a fragment.");

        return new Uri(uri.AbsoluteUri.TrimEnd('/') + "/");
    }

    public IAiProvider Create(AiProviderOption option, Uri endpoint, string? key)
    {
        endpoint = NormalizeEndpoint(option, endpoint.AbsoluteUri);
        if (option.Kind == AiProviderKind.Ollama)
            return new OllamaProvider(client, endpoint);
        if (option.RequiresKey && string.IsNullOrEmpty(key))
            throw new AiProviderException("Enter an API key for this provider.");
        if (!string.IsNullOrEmpty(key) && endpoint.Scheme != Uri.UriSchemeHttps && !endpoint.IsLoopback)
            throw new AiProviderException("Use HTTPS for an API key unless the endpoint is on this computer.");
        if (key is not null && (key.Length > 4096 || key.Any(character => character is < '!' or > '~')))
            throw new AiProviderException("Enter a valid API key without spaces or line breaks.");

        return option.Kind == AiProviderKind.Gemini
            ? new GeminiProvider(client, endpoint, key!)
            : new OpenAiProvider(client, endpoint, key, option.Kind == AiProviderKind.Custom);
    }
}
