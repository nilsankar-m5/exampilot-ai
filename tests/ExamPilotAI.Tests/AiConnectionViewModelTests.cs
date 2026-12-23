using System.IO;
using System.Net.Http;
using ExamPilotAI.Services.AI;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.ViewModels;
using Xunit;
using static ExamPilotAI.Tests.AiProviderTests;

namespace ExamPilotAI.Tests;

public sealed class AiConnectionViewModelTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("ExamPilotAI-Connection-");
    private string SettingsPath => Path.Combine(directory.FullName, "ai-settings.json");

    [Fact]
    public async Task RefreshAndRestartNeverSelectAnOllamaModelAutomatically()
    {
        var requests = 0;
        using var client = Client(request =>
        {
            requests++;
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/tags" => Json("""{"models":[{"name":"local-model"}]}"""),
                "/api/show" => Json("""{"capabilities":["completion"]}"""),
                "/api/chat" => StreamResponse("application/x-ndjson", "{\"message\":{\"content\":\"OK\"},\"done\":true}\n"),
                _ => throw new InvalidOperationException("Unexpected route.")
            });
        });
        var settings = new AiSettingsStore(SettingsPath);
        using var model = new AiConnectionViewModel(settings, new AiProviderFactory(client));
        Assert.Equal(0, requests);
        await model.ConnectAsync("");
        Assert.Equal(AiConnectionState.Failed, model.State);
        Assert.Equal(0, requests);
        await model.RefreshAsync("");
        Assert.Single(model.Models);
        Assert.Null(model.Model);
        model.Model = "local-model";
        await model.ConnectAsync("");
        Assert.True(model.IsConnected, model.Notice);
        Assert.False(model.CanEdit);
        Assert.Contains("local-model", model.ConnectedDetails);
        model.DisconnectCommand.Execute(null);
        Assert.True(model.CanEdit);
        Assert.False(model.IsConnected);
        Assert.Equal("local-model", model.Model);
        using var reopened = new AiConnectionViewModel(settings, new AiProviderFactory(client));
        Assert.Null(reopened.Model);
        Assert.Equal(AiConnectionState.Disconnected, reopened.State);
        Assert.Equal(4, requests);
    }

    [Fact]
    public async Task CloudKeyUsesDpapiAndResetPreservesSettings()
    {
        const string key = "test-dpapi-credential";
        using var client = Client(request => Task.FromResult(request.RequestUri!.AbsolutePath == "/v1/models"
            ? Json("""{"data":[{"id":"test-chat"}]}""")
            : StreamResponse("text/event-stream", "data: {\"choices\":[{\"delta\":{\"content\":\"OK\"}}]}\n\ndata: [DONE]\n\n")));
        var settings = new AiSettingsStore(SettingsPath);
        using var model = new AiConnectionViewModel(settings, new AiProviderFactory(client));
        model.SelectedProvider = model.Providers.Single(option => option.Kind == AiProviderKind.OpenAI);
        model.Model = "test-chat";
        await model.ConnectAsync(key);
        Assert.True(model.IsConnected, model.Notice);
        model.DisconnectCommand.Execute(null);
        var endpoint = new Uri("https://api.openai.com/v1/");
        Assert.DoesNotContain(key, await File.ReadAllTextAsync(SettingsPath, TestContext.Current.CancellationToken));
        Assert.Equal(key, new AiSettingsStore(SettingsPath).ReadKey(AiProviderKind.OpenAI, endpoint));
        Assert.Null(settings.ReadKey(AiProviderKind.OpenAI, new Uri("https://example.test/v1/")));
        Assert.DoesNotContain(key, model.Report.ToCopyText());
        await model.ResetKeyAsync();
        Assert.Null(settings.ReadKey(AiProviderKind.OpenAI, endpoint));
        Assert.Equal("test-chat", settings.ReadProfile(AiProviderKind.OpenAI)?.Model);
    }

    [Fact]
    public async Task ConnectingLocksSettingsAndCancellationReturnsToDisconnected()
    {
        var response = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var client = Client(_ => response.Task);
        using var model = new AiConnectionViewModel(new AiSettingsStore(SettingsPath), new AiProviderFactory(client));
        model.SelectedProvider = model.Providers.Single(option => option.Kind == AiProviderKind.OpenAI);
        model.Model = "test-chat";
        var connecting = model.ConnectAsync("test-credential");
        Assert.Equal(AiConnectionState.Connecting, model.State);
        Assert.False(model.CanEdit);
        Assert.False(model.IsConnected);
        Assert.True(model.CanCancel);
        model.CancelCommand.Execute(null);
        await connecting.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
        Assert.Equal(AiConnectionState.Disconnected, model.State);
        Assert.True(model.CanEdit);
        Assert.False(File.Exists(SettingsPath));
    }

    public void Dispose() => directory.Delete(recursive: true);
}
