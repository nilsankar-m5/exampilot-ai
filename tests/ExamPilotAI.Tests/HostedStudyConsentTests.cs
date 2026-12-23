using System.IO;
using ExamPilotAI.Services.AI;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.ViewModels;
using Xunit;
using static ExamPilotAI.Tests.AiProviderTests;

namespace ExamPilotAI.Tests;

public sealed class HostedStudyConsentTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("ExamPilotConsent-").FullName;

    [Fact]
    public async Task HostedRequestsWaitForAcknowledgmentAndEndpointChangesInvalidateIt()
    {
        using var storage = StudyStorage.Open(Path.Combine(folder, "Library"), Path.Combine(folder, "Settings"));
        var subject = storage.Repository.SaveSubject(null, "Topic", null);
        var material = storage.Repository.AddMaterial(subject, DocumentImporter.FromPastedText("Source", "Planning establishes objectives.")).MaterialId;
        var requests = new List<string>();
        using var client = Client(async request =>
        {
            if (request.Method == System.Net.Http.HttpMethod.Get)
                return Json("""{"data":[{"id":"chat-model"}]}""");
            requests.Add(await request.Content!.ReadAsStringAsync());
            return StreamResponse("text/event-stream", "data: {\"choices\":[{\"delta\":{\"content\":\"OK\"},\"finish_reason\":\"stop\"}]}\n\n");
        });
        using var ai = new AiConnectionViewModel(new AiSettingsStore(Path.Combine(folder, "Settings", "ai.json")), new AiProviderFactory(client));
        ai.SelectedProvider = AiProviderOption.All.Single(option => option.Kind == AiProviderKind.Custom);
        await ConnectAsync("https://first.example/v1");
        var learning = new LearningViewModel(storage, ai, new StudyViewModel(storage, storage.Repository.ListSubjects()));
        await learning.OpenAsync();
        await learning.AttachMaterialsAsync([material]);
        learning.Input = "What does planning establish?";
        var confirmations = 0;
        var accepted = false;
        learning.ConfirmHostedStudy = session =>
        {
            Assert.NotNull(session.Endpoint);
            confirmations++;
            return accepted;
        };

        await learning.SendCommand.ExecuteAsync(null);
        Assert.Equal(1, confirmations);
        Assert.Single(requests);
        Assert.Empty(learning.Messages);
        Assert.Empty(storage.Learning.Messages(learning.ActiveSession!.Id));
        Assert.Equal("What does planning establish?", learning.Input);
        accepted = true;
        await learning.SendCommand.ExecuteAsync(null);
        Assert.Equal(2, confirmations);
        Assert.Equal(2, requests.Count);
        Assert.Contains("Planning establishes objectives.", requests[1]);
        Assert.Equal(2, learning.Messages.Count);
        await learning.QuickSummaryCommand.ExecuteAsync(null);
        Assert.Equal(2, confirmations);
        Assert.Equal(3, requests.Count);

        ai.DisconnectCommand.Execute(null);
        await ConnectAsync("https://second.example/v1");
        accepted = false;
        await learning.QuickSummaryCommand.ExecuteAsync(null);
        Assert.Equal(3, confirmations);
        Assert.Equal(4, requests.Count);
        Assert.Contains("Reply with the word OK.", requests[^1]);
        Assert.Equal(4, learning.Messages.Count);

        async Task ConnectAsync(string endpoint)
        {
            ai.Endpoint = endpoint;
            ai.Model = "chat-model";
            await ai.ConnectAsync("");
            Assert.True(ai.IsConnected, ai.Notice);
        }
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);
}
