using System.IO;
using ExamPilotAI.Data;
using ExamPilotAI.Data.Repositories;
using ExamPilotAI.Models;
using ExamPilotAI.Services.AI;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Settings;
using Microsoft.Data.Sqlite;
using Xunit;

namespace ExamPilotAI.Tests;

public sealed class StudyDatabaseTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("ExamPilotAI-").FullName;

    private StudyDatabase Database => new(Path.Combine(directory, "Data", "exampilot.db"));

    [Fact]
    public void InitializeCreatesVersionedWalDatabaseWithForeignKeys()
    {
        Database.Initialize();

        using var connection = Database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";
        Assert.Equal(9L, command.ExecuteScalar());
        command.CommandText = "PRAGMA journal_mode;";
        Assert.Equal("wal", command.ExecuteScalar());
        command.CommandText = "PRAGMA foreign_keys;";
        Assert.Equal(1L, command.ExecuteScalar());
        command.CommandText = "SELECT count(*) FROM app_settings;";
        Assert.Equal(0L, command.ExecuteScalar());
        command.CommandText = "SELECT count(*) FROM pragma_table_info('offline_practice_items') WHERE name = 'source_material_id';";
        Assert.Equal(1L, command.ExecuteScalar());
    }

    [Fact]
    public void MigratingVersionOnePreservesStoredSettingsAndCanBeRepeated()
    {
        Directory.CreateDirectory(Path.Combine(directory, "Data"));
        using (var connection = Database.OpenConnection())
        {
            using var insert = connection.CreateCommand();
            insert.CommandText = """
                CREATE TABLE app_settings (key TEXT NOT NULL PRIMARY KEY, value TEXT NOT NULL);
                INSERT INTO app_settings (key, value) VALUES ($key, $value);
                PRAGMA user_version = 1;
                """;
            insert.Parameters.AddWithValue("$key", "sample");
            insert.Parameters.AddWithValue("$value", "saved");
            insert.ExecuteNonQuery();
        }

        Database.Initialize();
        Database.Initialize();

        using var reopened = Database.OpenConnection();
        using var select = reopened.CreateCommand();
        select.CommandText = "SELECT value FROM app_settings WHERE key = $key;";
        select.Parameters.AddWithValue("$key", "sample");
        Assert.Equal("saved", select.ExecuteScalar());
        select.CommandText = "SELECT count(*) FROM subjects;";
        Assert.Equal(0L, select.ExecuteScalar());
    }

    [Fact]
    public void InitializeRejectsNewerSchemaWithoutChangingItsVersion()
    {
        Database.Initialize();
        using var connection = Database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version = 10;";
        command.ExecuteNonQuery();

        Assert.Throws<InvalidOperationException>(() => Database.Initialize());
        command.CommandText = "PRAGMA user_version;";
        Assert.Equal(10L, command.ExecuteScalar());
    }

    [Fact]
    public void AddsPracticeToVersionFiveAndPreservesStudyAndLearningRows()
    {
        var database = PracticeMigrationFixture.CreateVersionFiveLibrary(directory);
        var study = new StudyRepository(database);
        var subject = study.SaveSubject(null, "Study", null);
        study.AddMaterial(subject, DocumentImporter.FromPastedText("Page", "Planning sets study objectives."));
        var topic = Assert.Single(Assert.Single(study.ListChapters(subject)).Topics);
        study.SaveTopicNote(topic.Id, "Keep this note.");
        var learning = new LearningRepository(database);
        var chat = learning.CreateSession();

        using var storage = StudyStorage.Open(directory, Path.Combine(directory, "Settings"));
        Assert.Equal("Keep this note.", study.ReadTopicNote(topic.Id));
        Assert.Equal(chat, Assert.Single(learning.Sessions()).Id);
        Assert.Empty(storage.Practice.List(subject, null, null, OfflinePracticeMode.Flashcard));
    }

    [Fact]
    public void RepairsExactMissingColumnFailureWithoutLosingLibraryDataOrUnmatchedPractice()
    {
        var database = PracticeMigrationFixture.CreateVersionFiveLibrary(directory);
        var study = new StudyRepository(database);
        var subject = study.SaveSubject(null, "Study", "Keep these remarks.");
        var material = study.AddMaterial(subject, DocumentImporter.FromPastedText("Original", "Planning means setting specific study objectives.")).MaterialId;
        var chapter = Assert.Single(study.ListChapters(subject));
        var topic = Assert.Single(chapter.Topics);
        study.SaveTopicNote(topic.Id, "Keep this note.");
        var learning = new LearningRepository(database);
        var chat = learning.CreateSession();
        var turn = learning.BeginTurn(chat, LearningAction.Summary, "Summarize this discussion.", []);
        learning.CompleteSummary(turn, "Keep this summary.", "");
        var settingsFolder = Path.Combine(directory, "Settings");
        var settingsPath = Path.Combine(settingsFolder, "ai-settings.json");
        var settings = new AiSettingsStore(settingsPath);
        var endpoint = new Uri("https://test.example/v1/");
        settings.SaveValidated(AiProviderKind.Custom, endpoint, "fixture-model", "fixture-key");
        var settingsBefore = File.ReadAllBytes(settingsPath);

        PracticeMigrationFixture.ApplyEarlyVersionSix(database);
        using (var connection = database.OpenConnection())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                INSERT INTO offline_practice_items VALUES
                    (41, $subject, $chapter, $topic, 0, 'Edited prompt', 'EDITED PROMPT', 'study objectives', 1,
                     'PLANNING', 'Original', NULL, 'Planning means setting specific study objectives.', 'original time'),
                    (42, $subject, $chapter, $topic, 0, 'Keep snapshot', 'KEEP SNAPSHOT', 'historical answer', 1,
                     NULL, 'Unmatched', 9, 'Keep the historical answer.', 'original time');
                """;
            command.Parameters.AddWithValue("$subject", subject);
            command.Parameters.AddWithValue("$chapter", chapter.Id);
            command.Parameters.AddWithValue("$topic", topic.Id);
            command.ExecuteNonQuery();
        }

        var error = Assert.Throws<SqliteException>(() =>
            new OfflinePracticeRepository(database, study).List(subject, chapter.Id, topic.Id, OfflinePracticeMode.Flashcard));
        Assert.Equal(1, error.SqliteErrorCode);
        Assert.Contains("no such column: i.source_material_id", error.Message);

        using (var storage = StudyStorage.Open(directory, settingsFolder))
        {
            var items = storage.Practice.List(subject, chapter.Id, topic.Id, OfflinePracticeMode.Flashcard);
            Assert.Collection(items,
                linked =>
                {
                    Assert.Equal(41, linked.Id);
                    Assert.Equal("Edited prompt", linked.Prompt);
                    Assert.Equal("study objectives", linked.Answer);
                    Assert.True(linked.Reviewed);
                },
                unmatched =>
                {
                    Assert.Equal(42, unmatched.Id);
                    Assert.Equal("Keep the historical answer.", unmatched.Excerpt);
                });
            Assert.Equal(0, storage.Practice.Generate(new(subject, chapter.Id, topic.Id), OfflinePracticeMode.Flashcard).Saved);
            Assert.Equal("Keep this note.", storage.Repository.ReadTopicNote(topic.Id));
            Assert.Equal("Keep these remarks.", Assert.Single(storage.Repository.ListSubjects()).Remarks);
            Assert.Equal("Keep this summary.", storage.Learning.ReadSummary(Assert.Single(storage.Learning.SavedItems()).Id)?.Body);
            Assert.Equal(2, storage.Learning.Messages(chat).Count);
            Assert.Equal(settingsBefore, File.ReadAllBytes(settingsPath));
            Assert.Equal("fixture-key", settings.ReadKey(AiProviderKind.Custom, endpoint));
            using var connection = database.OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT source_material_id FROM offline_practice_items WHERE id = 41;";
            Assert.Equal(material, command.ExecuteScalar());
            command.CommandText = "SELECT source_material_id FROM offline_practice_items WHERE id = 42;";
            Assert.Equal(DBNull.Value, command.ExecuteScalar());
            command.CommandText = "PRAGMA foreign_key_check;";
            Assert.Null(command.ExecuteScalar());
            Assert.True(storage.Repository.RemoveFromSubject(subject, material));
            Assert.Equal(42, Assert.Single(storage.Practice.List(subject, null, null, OfflinePracticeMode.Flashcard)).Id);
        }

        using var reopened = StudyStorage.Open(directory, settingsFolder);
        Assert.Equal(42, Assert.Single(reopened.Practice.List(subject, null, null, OfflinePracticeMode.Flashcard)).Id);
    }

    [Fact]
    public void ConfirmedResetRollsBackOnFailureAndPreservesSettingsAndOriginals()
    {
        var original = Path.Combine(directory, "original.txt");
        File.WriteAllText(original, "external");
        using var storage = StudyStorage.Open(directory, Path.Combine(directory, "settings"));
        storage.Repository.SaveSubject(null, "Study", null);
        storage.Learning.CreateSession();
        using var connection = Database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO app_settings VALUES ('keep','value');
            INSERT INTO practice_sessions(label,started_utc,finished_utc,state) VALUES ('set','a','b','complete');
            CREATE TRIGGER block_reset BEFORE DELETE ON subjects BEGIN SELECT RAISE(ABORT,'blocked'); END;
            """;
        command.ExecuteNonQuery();
        Assert.Throws<SqliteException>(() => storage.ResetConfirmed());
        Assert.Single(storage.Repository.ListSubjects());
        Assert.Single(storage.Learning.Sessions());
        command.CommandText = "DROP TRIGGER block_reset; DELETE FROM practice_sessions;";
        Assert.Throws<SqliteException>(() => command.ExecuteNonQuery());
        storage.ResetConfirmed();
        storage.ResetConfirmed();
        Assert.Empty(storage.Repository.ListSubjects());
        Assert.Empty(storage.Learning.Sessions());
        Assert.Equal(directory, storage.Folder);
        Assert.Equal("external", File.ReadAllText(original));
        using var reopened = Database.OpenConnection();
        using var check = reopened.CreateCommand();
        check.CommandText = "SELECT value FROM app_settings WHERE key='keep'";
        Assert.Equal("value", check.ExecuteScalar());
        check.CommandText = "SELECT count(*) FROM practice_sessions";
        Assert.Equal(0L, check.ExecuteScalar());
        check.CommandText = "PRAGMA integrity_check";
        Assert.Equal("ok", check.ExecuteScalar());
    }


    [Fact]
    public void InterruptedPointerReplacementKeepsRelocatedLibraryAndProtectedSettings()
    {
        var config = Path.Combine(directory, "config");
        var moved = Path.Combine(directory, "moved");
        var blocked = Path.Combine(directory, "blocked");
        var file = Path.Combine(config, "ai-settings.json");
        var endpoint = new Uri("https://example.org/");
        using (var store = StudyStorage.Open(directory, config))
        {
            store.Repository.SaveSubject(null, "retained", null);
            store.MigrateTo(moved);
            new AiSettingsStore(file).SaveValidated(AiProviderKind.Custom, endpoint, "fixture", "synthetic-key");
            using var hold = File.Open(Path.Combine(config, "study-location.txt"), FileMode.Open, FileAccess.Read, FileShare.Read);
            Assert.True(Record.Exception(() => store.MigrateTo(blocked)) is IOException or UnauthorizedAccessException);
            Assert.Equal(moved, store.Folder);
        }
        using (var recovered = StudyStorage.Open(directory, config))
        {
            Assert.Equal(moved, recovered.Folder);
            Assert.Single(recovered.Repository.ListSubjects());
            recovered.MigrateTo(Path.Combine(directory, "retry"));
            recovered.ResetConfirmed();
        }
        using var restart = StudyStorage.Open(directory, config);
        Assert.Equal(Path.Combine(directory, "retry"), restart.Folder);
        Assert.Empty(restart.Repository.ListSubjects());
        Assert.Equal("synthetic-key", new AiSettingsStore(file).ReadKey(AiProviderKind.Custom, endpoint));
        Assert.DoesNotContain("synthetic-key", File.ReadAllText(file));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
