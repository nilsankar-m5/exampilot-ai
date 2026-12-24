using System.IO;
using ExamPilotAI.Data.Migrations;
using ExamPilotAI.Data.Repositories;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.Services.Study;
using Microsoft.Data.Sqlite;
using Xunit;

namespace ExamPilotAI.Tests;

public sealed class ScoredPracticeTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("ExamPilot-M5-").FullName;
    private string Library => Path.Combine(directory, "Library");
    private static readonly DateTimeOffset Start = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void UpgradesSchemaEightAndResumesAndRetakesSavedQuestionsOffline()
    {
        var database = CreateVersionEight();
        var oldStudy = new StudyRepository(database);
        var oldLearning = new LearningRepository(database);
        var subject = SeedQuestions(oldStudy, oldLearning, 5);
        var topic = Assert.Single(Assert.Single(oldStudy.ListChapters(subject)).Topics);
        oldStudy.SaveTopicNote(topic.Id, "Retained from M4");
        long id;
        long questionId;
        using (var storage = OpenStorage())
        {
            var bank = storage.QuestionBank.List();
            Assert.Equal(5, bank.Count);
            Assert.Equal("Retained from M4", storage.Repository.ReadTopicNote(topic.Id));
            Assert.All(bank, question => { Assert.Equal(subject, question.SubjectId); Assert.NotNull(question.TopicId); });
            questionId = bank[0].Id;
            Assert.True(storage.QuestionBank.ToggleBookmark(questionId));
            var first = storage.ScoredPractice.Start("Planning", bank, Start);
            id = first.Id;
            storage.ScoredPractice.SelectAnswer(id, 0, 0, 400);
            storage.ScoredPractice.SelectAnswer(id, 1, 1, 650);
            storage.ScoredPractice.SelectAnswer(id, 1, null, 1000);
            Assert.Throws<ArgumentOutOfRangeException>(() => storage.ScoredPractice.SelectAnswer(id, 1, 4, 1100));
        }
        using var reopened = OpenStorage();
        var draft = Assert.IsType<ScoredAttempt>(reopened.ScoredPractice.Draft());
        Assert.Equal(id, draft.Id);
        Assert.Equal(1000, draft.ElapsedMilliseconds);
        Assert.True(Assert.Single(reopened.QuestionBank.List(), question => question.Id == questionId).Bookmarked);
        var finished = reopened.ScoredPractice.Finish(id, Start.AddMinutes(1), 1250);
        Assert.Equal(new PracticeScore(5, 1, 1), finished.Score);
        Assert.Equal(4, finished.Score.Unanswered);
        Assert.Equal(1d, finished.Score.Accuracy);
        Assert.Equal(1250, reopened.ScoredPractice.Finish(id, Start.AddMinutes(2), 9999).ElapsedMilliseconds);
        Assert.Throws<InvalidOperationException>(() => reopened.ScoredPractice.SelectAnswer(id, 0, 2, 2000));
        reopened.ScoredPractice.Abandon(id);
        var retake = reopened.ScoredPractice.Start("Planning", reopened.QuestionBank.List(), Start.AddMinutes(2));
        Assert.NotEqual(id, retake.Id);
        var blank = reopened.ScoredPractice.Finish(retake.Id, Start.AddMinutes(3), 200);
        Assert.Null(blank.Score.Accuracy);
        Assert.Equal(2, reopened.ScoredPractice.History().Count);

        using var sql = database.OpenConnection();
        using var update = sql.CreateCommand();
        update.CommandText = $"UPDATE practice_answers SET prompt = 'changed' WHERE session_id = {id};";
        Assert.Throws<SqliteException>(() => update.ExecuteNonQuery());
        reopened.Repository.DeleteSubject(subject);
        Assert.Equal(finished.Score, reopened.ScoredPractice.Read(id)?.Score);
        Assert.Equal(finished.Answers[0].TopicScopeId, reopened.ScoredPractice.Read(id)?.Answers[0].TopicScopeId);
        Assert.Null(reopened.QuestionBank.List()[0].SubjectId);
        Assert.All(reopened.QuestionBank.List(), question => Assert.False(question.CanPractise));
    }

    [Fact]
    public void FailedVersionNineMigrationRollsBackTheEntireUpgrade()
    {
        var database = CreateVersionEight();
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE bookmarks (version_eight_fixture TEXT);";
        command.ExecuteNonQuery();
        Assert.Throws<SqliteException>(database.Initialize);
        command.CommandText = "PRAGMA user_version;";
        Assert.Equal(8L, command.ExecuteScalar());
        command.CommandText = "SELECT count(*) FROM sqlite_master WHERE name IN ('practice_sessions', 'practice_answers', 'practice_scopes');";
        Assert.Equal(0L, command.ExecuteScalar());
    }

    [Fact]
    public void ReportsUseRawCountsAndRequireDistinctEvidenceAcrossAttempts()
    {
        using var storage = OpenStorage();
        SeedQuestions(storage.Repository, storage.Learning, 5);
        var bank = storage.QuestionBank.List();
        var repository = storage.ScoredPractice;
        var first = repository.Start("Planning", bank, Start);
        for (var index = 0; index < 5; index++)
            repository.SelectAnswer(first.Id, index, 1, 100);
        repository.Finish(first.Id, Start.AddMinutes(1), 100);
        Assert.Equal("More practice needed", Assert.Single(Report().Topics).Assessment);
        var second = repository.Start("Planning", bank.Take(1).ToArray(), Start.AddMinutes(2));
        repository.SelectAnswer(second.Id, 0, 0, 200);
        repository.Finish(second.Id, Start.AddMinutes(3), 200);
        var report = Report();
        Assert.Equal(new PracticeScore(6, 6, 1), report.Score);
        Assert.Equal(1d / 6d, report.Score.Accuracy);
        Assert.Equal("Revisit", Assert.Single(report.Topics).Assessment);
        Assert.Equal(5, Assert.Single(report.Topics).DistinctAnswered);
        Assert.Equal(300, report.ElapsedMilliseconds);

        var third = repository.Start("Planning", bank, Start.AddMinutes(4));
        for (var index = 0; index < 5; index++)
            repository.SelectAnswer(third.Id, index, 0, 300);
        repository.Finish(third.Id, Start.AddMinutes(5), 300);
        Assert.Equal("Strong", Assert.Single(Report().Topics).Assessment);
        storage.Learning.FlagQuestion(bank[0].Id, true);
        Assert.Equal("More practice needed", Assert.Single(Report().Topics).Assessment);
        Assert.Equal(11, Report().Score.Presented);

        PracticeReport Report() => PracticeReport.Create(repository.History(), repository.Scopes(),
            repository.FlaggedQuestions(), null, null, 0);
    }

    [Fact]
    public void ElapsedTimePausesAndUsesOnlyMonotonicTime()
    {
        var time = new ManualClock();
        var clock = new PracticeClock(time);
        clock.Reset(250);
        clock.Resume();
        time.Tick = 500;
        clock.Pause();
        time.Tick = 2000;
        Assert.Equal(750, clock.ElapsedMilliseconds);
        clock.Resume();
        time.Tick = 2250;
        Assert.Equal(1000, clock.ElapsedMilliseconds);
    }

    internal static long SeedQuestions(StudyRepository study, LearningRepository learning, int count)
    {
        var subject = study.SaveSubject(null, "Methods", null);
        const string evidence = "Planning establishes goals and deadlines.";
        var material = study.AddMaterial(subject, DocumentImporter.FromPastedText("Study notes",
            "Chapter 1: Methods\n\nTopic 1: Planning\n\n" + evidence)).MaterialId;
        var session = learning.CreateSession();
        var turn = learning.BeginTurn(session, LearningAction.Mcq, "Generate questions",
            [new("source", "Study notes", null, evidence, subject, material, null)]);
        learning.CompleteQuestions(turn, Enumerable.Range(1, count).Select(number =>
            new GeneratedQuestion($"Planning question {number}?", ["Goals", "Costs", "Teams", "Income"], 0,
                evidence, "Planning", QuestionDifficulty.Easy, "source", $"PLANNING QUESTION {number}")).ToArray(), QuestionDifficulty.Easy);
        return subject;
    }

    private ExamPilotAI.Data.StudyDatabase CreateVersionEight()
    {
        var database = PracticeMigrationFixture.CreateVersionFiveLibrary(Library);
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = AddOfflinePractice.Sql + "PRAGMA user_version = 7;" + AddPracticeDismissals.Sql;
        command.ExecuteNonQuery();
        return database;
    }

    private StudyStorage OpenStorage() => StudyStorage.Open(Library, Path.Combine(directory, "Settings"));

    [Fact]
    public void SyntheticLibraryTimings()
    {
        using var store = OpenStorage();
        var subject = SeedQuestions(store.Repository, store.Learning, 5);
        var bank = store.QuestionBank.List();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 200; i++)
        {
            var content = $"Chapter {i+1}: Economics\nTopic 1: Planning\n" +
                string.Join(" ", Enumerable.Range(0, 100).Select(j => $"Planning allocates scarce resources in example {i} case {j}."));
            store.Repository.AddMaterial(subject, DocumentImporter.FromPastedText($"Notes {i}", content));
        }
        var import = watch.ElapsedMilliseconds;
        for (int i = 0; i < 100; i++)
        {
            var attempt = store.ScoredPractice.Start("Test", bank, Start);
            store.ScoredPractice.SelectAnswer(attempt.Id, 0, 0, 1000);
            store.ScoredPractice.Finish(attempt.Id, Start.AddMinutes(1), 60000);
        }
        store.Dispose();
        watch.Restart();
        using var reopened = OpenStorage();
        Assert.Single(reopened.Repository.ListSubjects());
        var startup = watch.ElapsedMilliseconds;
        watch.Restart();
        var hits = reopened.Repository.Search(subject, "resources");
        var search = watch.ElapsedMilliseconds;
        Assert.NotEmpty(hits);
        watch.Restart();
        var report = PracticeReport.Create(reopened.ScoredPractice.History(), reopened.ScoredPractice.Scopes(), new HashSet<long>(), null, null, 0);
        var elapsed = watch.ElapsedMilliseconds;
        Assert.Equal(100, report.History.Count);
        TestContext.Current.TestOutputHelper!.WriteLine($"import={import} startup={startup} search={search} hits={hits.Count} report={elapsed} ms");
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private sealed class ManualClock : TimeProvider
    {
        public long Tick { get; set; }
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Tick;
    }
}
