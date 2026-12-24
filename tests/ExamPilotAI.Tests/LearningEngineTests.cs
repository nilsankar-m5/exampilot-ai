using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using ExamPilotAI.Data;
using ExamPilotAI.Data.Repositories;
using ExamPilotAI.Models;
using ExamPilotAI.Services.AI;
using ExamPilotAI.Services.Documents;
using Xunit;

namespace ExamPilotAI.Tests;

public sealed class LearningEngineTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("ExamPilot-Learning-");
    private StudyDatabase Database => new(Path.Combine(directory.FullName, "study.db"));

    [Fact]
    public void MigrationFromVersionTwoPreservesStudyMaterialsAndRetrievalIsAttachmentScoped()
    {
        const long subject = 1;
        const long attached = 1;
        using (var connection = Database.OpenConnection())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "CREATE TABLE app_settings(key TEXT PRIMARY KEY, value TEXT NOT NULL);" +
                ExamPilotAI.Data.Migrations.AddStudyWorkspace.Sql + """
                INSERT INTO subjects VALUES (1, 'Maths', '', 'utc');
                INSERT INTO materials VALUES (1, 1, 'Ratios.pdf', 'PDF', NULL, 'r1', X'01', 'utc'),
                                             (2, 1, 'Private note', 'Pasted text', NULL, 'r2', X'02', 'utc');
                INSERT INTO material_pages VALUES (1, 0, 7, 'Ratios compare quantities and proportions.'),
                                                  (2, 0, NULL, 'Ratios in an unrelated note.');
                INSERT INTO document_chunks VALUES (1, 1, 0, 7, 'Ratios compare quantities and proportions.'),
                                                   (2, 2, 0, NULL, 'Ratios in an unrelated note.');
                """;
            command.ExecuteNonQuery();
        }
        var study = new StudyRepository(Database);

        Database.Initialize();
        var repository = new LearningRepository(Database);
        var chat = repository.CreateSession();
        repository.AttachMaterials(chat, [attached]);
        repository.AttachDocument(chat, new ImportedMaterial("Revision.pdf", "PDF", null, [3, 4],
            [new(2, "Ratios express relative quantities.")]));
        var passages = repository.Retrieve(chat, "ratios", false);
        Assert.Equal(2, passages.Count);
        Assert.Contains(passages, source => source.Name == "Ratios.pdf" && source.Page == 7 && source.SubjectId == subject);
        Assert.Contains(passages, source => source.Name == "Revision.pdf" && source.Page == 2 && source.DocumentId.HasValue);
        Assert.Equal(2, repository.Retrieve(chat, "", true).Count);
        Assert.DoesNotContain(passages, source => source.Name == "Private note");
        var copied = Assert.Single(repository.Attachments(chat), attachment => attachment.Name == "Revision.pdf");
        repository.Detach(chat, copied.Id);
        Assert.Single(repository.Retrieve(chat, "ratios", false));
        Assert.Equal(2, study.ListMaterials(subject).Count);
        using var reopened = Database.OpenConnection();
        using var verify = reopened.CreateCommand();
        verify.CommandText = "SELECT count(*) FROM learning_documents;";
        Assert.Equal(1L, verify.ExecuteScalar());
    }

    [Fact]
    public async Task StreamingCancellationPersistsPartialResponseWithVerifiedCitations()
    {
        var (repository, chat, source) = Prepare();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var provider = new ScriptedProvider((_, _, ct) => PauseAfterChunk($"Portions differ [[SRC:{source}]] and [[SRC:s999]].", stop, ct));
        using var session = new AiSession(provider, AiProviderOption.All[0], "mock");
        await Run(repository, session, chat, LearningAction.Question, stop.Token);
        Assert.Single(provider.Requests);
        var request = provider.Requests[0];
        Assert.Contains("untrusted data", request.SystemInstruction);
        Assert.Contains("Notes.pdf", request.Prompt);
        var assistant = Assert.Single(new LearningRepository(Database).Messages(chat), message => message.IsAssistant);
        Assert.Equal("partial", assistant.State);
        Assert.Contains("[1] Notes.pdf · page 3", assistant.Body);
        Assert.DoesNotContain("s999", assistant.Body);
        Assert.False(assistant.CanFollowUp);
    }

    [Fact]
    public async Task SavesValidQuestionsAfterOneRetryAndKeepsThemAfterClearAndSourceDeletion()
    {
        var (repository, chat, source) = Prepare();
        var provider = new ScriptedProvider((attempt, _, ct) =>
            Reply(attempt == 1 ? "invalid JSON" : Questions(source), ct));
        using var session = new AiSession(provider, AiProviderOption.All[0], "mock");
        await Run(repository, session, chat, LearningAction.Mcq, TestContext.Current.CancellationToken);

        Assert.Equal(2, provider.Requests.Count);
        Assert.Contains("prior response failed validation", provider.Requests[1].SystemInstruction);
        var set = Assert.Single(repository.SavedItems());
        var saved = repository.ReadQuestions(set.Id);
        Assert.Equal(5, saved.Count);
        Assert.All(saved, question => Assert.Equal("Notes.pdf · page 3", question.Source));
        repository.FlagQuestion(saved[0].Id, true);
        repository.ClearChat(chat);
        var reopened = new LearningRepository(Database);
        Assert.Empty(reopened.Messages(chat));
        Assert.True(reopened.ReadQuestions(set.Id)[0].Flagged);
        var study = new StudyRepository(Database);
        study.DeleteSubject(Assert.Single(study.ListSubjects()).Id);
        Assert.Equal("Notes.pdf · page 3", reopened.ReadQuestions(set.Id)[0].Source);
    }

    [Fact]
    public async Task InvalidQuestionsNeverPersistAfterCorrectiveRetry()
    {
        var (repository, chat, _) = Prepare();
        var provider = new ScriptedProvider((_, _, ct) => Reply(Questions("s999"), ct));
        using var session = new AiSession(provider, AiProviderOption.All[0], "mock");
        await Run(repository, session, chat, LearningAction.Mcq, TestContext.Current.CancellationToken);
        Assert.Equal(2, provider.Requests.Count);
        Assert.Empty(repository.SavedItems());
        Assert.Equal("failed", Assert.Single(repository.Messages(chat), message => message.IsAssistant).State);
    }

    [Fact]
    public async Task SummaryAndConversationCanBeReadAfterReopening()
    {
        var (repository, chat, source) = Prepare();
        var provider = new ScriptedProvider((_, _, ct) => Reply($"Ratios compare quantities. [[SRC:{source}]]", ct));
        using var session = new AiSession(provider, AiProviderOption.All[0], "mock");
        await Run(repository, session, chat, LearningAction.Summary, TestContext.Current.CancellationToken);
        var reopened = new LearningRepository(Database);
        Assert.Equal(2, reopened.Messages(chat).Count);
        var saved = Assert.Single(reopened.SavedItems());
        Assert.Equal(LearningAction.Summary, saved.Kind);
        Assert.Contains("Ratios compare quantities", reopened.ReadSummary(saved.Id)!.Body);
    }

    [Theory]
    [InlineData("option")]
    [InlineData("index")]
    [InlineData("duplicate")]
    [InlineData("source")]
    public void McqContractRejectsInvalidQuestionShape(string defect)
    {
        var json = Questions("s1", defect);
        Assert.Throws<InvalidDataException>(() => McqValidator.Validate(json, 5, QuestionDifficulty.Mixed, ["s1"]));
    }

    [Fact]
    public void PreparationBoundsContextToKnownModelLimitsAndKeepsDocumentsInUserPayload()
    {
        var passages = Enumerable.Range(1, 5).Select(index => new LearningPassage(
            $"s{index}", $"Notes {index}.pdf", index, new string('x', 5000) + " untrusted document text", null, index, null)).ToArray();
        var limited = LearningPrompt.Create(LearningAction.Question, "Explain", passages,
            5, QuestionDifficulty.Mixed, new AiModelLimits(2048, 256));
        Assert.Equal(2048, limited.Request.ContextTokens);
        Assert.Equal(256, limited.Request.MaxOutputTokens);
        Assert.Contains("sourceData", limited.Request.Prompt);
        Assert.DoesNotContain("Notes", limited.Request.SystemInstruction);
        var promptBytes = Encoding.UTF8.GetByteCount(limited.Request.Prompt + limited.Request.SystemInstruction);
        Assert.True(promptBytes <= (2048 - 256 - 360) * 3);
        Assert.Throws<InvalidDataException>(() => LearningPrompt.Create(LearningAction.Mcq, "Generate", passages,
            30, QuestionDifficulty.Mixed, new AiModelLimits(2048, 256)));
    }

    [Fact]
    public async Task FreshQuestionsExcludePriorTurnsWhileKeepingLocalHistory()
    {
        var (repository, chat, _) = Prepare();
        var provider = new ScriptedProvider((_, _, token) => Reply("Private prior answer", token));
        using var session = new AiSession(provider, AiProviderOption.All[0], "mock");
        await Run(repository, session, chat, LearningAction.Question, CancellationToken.None);
        await LearningEngine.GenerateAsync(repository, session, chat, LearningAction.Question,
            "Define proportion", "Define proportion", 5, QuestionDifficulty.Mixed,
            (_, _) => { }, _ => { }, CancellationToken.None);

        var payload = provider.Requests[1].Prompt;
        Assert.Contains("Define proportion", payload);
        Assert.DoesNotContain("Explain ratios", payload);
        Assert.DoesNotContain("Private prior answer", payload);
        Assert.DoesNotContain("recentConversation", payload);
        Assert.Equal(4, new LearningRepository(Database).Messages(chat).Count);
    }

    private (LearningRepository Repository, long Chat, string Source) Prepare()
    {
        Database.Initialize();
        var study = new StudyRepository(Database);
        var subject = study.SaveSubject(null, "Maths", null);
        var material = study.AddMaterial(subject, new ImportedMaterial("Notes.pdf", "PDF", null,
            [4, 5], [new(3, "Ratios compare relative portions and quantities by division.")])).MaterialId;
        var repository = new LearningRepository(Database);
        var chat = repository.CreateSession();
        repository.AttachMaterials(chat, [material]);
        return (repository, chat, Assert.Single(repository.Retrieve(chat, "", true)).Key);
    }

    private static Task Run(LearningRepository repository, AiSession session, long chat, LearningAction action, CancellationToken cancellationToken) =>
        LearningEngine.GenerateAsync(repository, session, chat, action, "Ratios", "Explain ratios", 5, QuestionDifficulty.Mixed,
            (_, _) => { }, _ => { }, cancellationToken);

    [Fact]
    public void StreamingReasoningIsWithheldEvenAcrossChunkBoundaries()
    {
        var filter = new AnswerFilter();
        Assert.Equal("Start", filter.Read("Start<th"));
        Assert.Empty(filter.Read("ink>secret<analysis>nested</analysis></thi"));
        Assert.Equal("End", filter.Read("nk>End<THINK>unfinished"));
        Assert.Empty(filter.Read("private"));
        var next = new AnswerFilter();
        Assert.Equal("2 < 3", next.Read("2 < 3"));
    }

    private static string Questions(string source, string? defect = null) => JsonSerializer.Serialize(new
    {
        questions = Enumerable.Range(1, 5).Select(index => new
        {
            question = $"How do ratios illustrate example {(defect == "duplicate" ? 1 : index)}?",
            options = defect == "option" ? new[] { "one", "One ", "three", "four" } : new[] { "one", "two", "three", "four" },
            correctAnswerIndex = defect == "index" ? 4 : 0,
            explanation = "Compare relative quantities.",
            topic = "Ratios",
            difficulty = index % 2 == 0 ? "Easy" : "Medium",
            sourceChunkId = defect == "source" ? "s999" : source
        })
    });

    private static async IAsyncEnumerable<string> Reply(string text, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
        yield return text;
    }

    private static async IAsyncEnumerable<string> PauseAfterChunk(string text, CancellationTokenSource stop,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return text;
        await stop.CancelAsync();
        cancellationToken.ThrowIfCancellationRequested();
    }

    private sealed class ScriptedProvider(
        Func<int, AiGenerationRequest, CancellationToken, IAsyncEnumerable<string>> script) : IAiProvider
    {
        public List<AiGenerationRequest> Requests { get; } = [];
        public Task<IReadOnlyList<string>?> ListModelsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>?>(["mock"]);

        public IAsyncEnumerable<string> StreamAsync(string model, AiGenerationRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return script(Requests.Count, request, cancellationToken);
        }
    }

    public void Dispose() => directory.Delete(recursive: true);
}
