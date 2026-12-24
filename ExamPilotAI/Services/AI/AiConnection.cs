using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;

namespace ExamPilotAI.Services.AI;

public sealed record AiConnectionReport(
    string Endpoint = "Pending", string Authentication = "Pending", string Model = "Pending",
    string Response = "Pending", string Streaming = "Pending", string Latency = "Pending")
{
    public string ToCopyText() => string.Join(Environment.NewLine,
        "ExamPilot AI connection diagnostics",
        $"Endpoint accessibility: {Endpoint}", $"Authentication: {Authentication}",
        $"Model availability: {Model}", $"AI response: {Response}", $"Streaming capability: {Streaming}",
        $"Validation latency: {Latency}");
}

internal sealed record AiValidation(AiConnectionReport Report, string? Error);

internal static class AiConnectionValidator
{
    internal static async Task<AiValidation> ValidateAsync(
        IAiProvider provider, string model, bool usesKey, CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();
        var report = new AiConnectionReport(Authentication: usesKey ? "Pending" : "Not required");
        var testingStream = false;
        try
        {
            var models = await provider.ListModelsAsync(cancellationToken).ConfigureAwait(false);
            report = report with { Endpoint = "Reachable" };
            if (models is not null)
            {
                if (usesKey)
                    report = report with { Authentication = "Accepted" };
                if (!models.Contains(model, StringComparer.Ordinal))
                    return Finish(report with { Model = "Unavailable" }, "Refresh Models and select a model available to this endpoint.");
                report = report with { Model = "Listed" };
            }
            else
            {
                report = report with { Model = "Checking via response" };
            }

            testingStream = true;
            var receivedText = false;
            await foreach (var chunk in provider.StreamAsync(model, new("Reply with the word OK.", 128), cancellationToken)
                .WithCancellation(cancellationToken).ConfigureAwait(false))
                receivedText |= !string.IsNullOrWhiteSpace(chunk);

            return Finish(report with
            {
                Authentication = usesKey ? "Accepted" : "Not required",
                Model = receivedText ? "Validated" : report.Model,
                Response = receivedText ? "Received" : "No text",
                Streaming = "Verified"
            }, receivedText ? null : "The model returned no readable text. Select a text-capable model and retry.");
        }
        catch (AiProviderException ex)
        {
            if (ex.StatusCode is not null)
                report = report with { Endpoint = "Reachable" };
            if (ex.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                report = report with { Authentication = usesKey ? "Rejected" : "Access denied" };
            if (testingStream)
                report = ex.StreamingIssue ? report with { Streaming = "Failed" }
                    : report with { Response = "Failed" };
            else if (report.Endpoint == "Pending")
                report = report with { Endpoint = "Invalid response" };
            return Finish(report, ex.Message);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            return Finish(testingStream ? report with { Streaming = "Interrupted" }
                : report with { Endpoint = "Connection failed" }, "Could not communicate with the provider. Check the endpoint, network, or local service.");
        }

        AiValidation Finish(AiConnectionReport result, string? error) =>
            new(result with { Latency = $"{clock.Elapsed.TotalMilliseconds:F0} ms" }, error);
    }
}

public sealed class AiSession(IAiProvider provider, AiProviderOption option, string model, Uri? endpoint = null) : IDisposable
{
    private readonly CancellationTokenSource lifetime = new();
    private readonly object gate = new();
    private bool closed;

    public AiProviderOption Provider { get; } = option;
    public string Model { get; } = model;
    public Uri? Endpoint { get; } = endpoint;
    public AiModelLimits Limits => provider.GetLimits(Model);

    public async IAsyncEnumerable<string> StreamAsync(AiGenerationRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        CancellationTokenSource linked;
        lock (gate)
        {
            if (closed)
                throw new InvalidOperationException("Connect to an AI provider before sending a request.");
            linked = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token, cancellationToken);
        }

        using (linked)
        {
            linked.CancelAfter(TimeSpan.FromMinutes(3));
            var filter = new AnswerFilter();
            await foreach (var text in provider.StreamAsync(Model, request, linked.Token)
                .WithCancellation(linked.Token).ConfigureAwait(false))
            {
                linked.Token.ThrowIfCancellationRequested();
                if (filter.Read(text) is { Length: > 0 } answer) yield return answer;
            }
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (closed)
                return;
            closed = true;
        }
        try { lifetime.Cancel(); }
        finally { lifetime.Dispose(); }
    }
}
