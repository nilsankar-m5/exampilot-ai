using System.IO;
using System.Security.Cryptography;
using ExamPilotAI.Data;
using ExamPilotAI.Data.Migrations;
using ExamPilotAI.Data.Repositories;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Study;
using Xunit;

namespace ExamPilotAI.Tests;

public sealed class StructuredStudyTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("ExamPilotOutline-");
    private StudyDatabase Database => new(Path.Combine(folder.FullName, "study.db"));

    [Fact]
    public void ExtractsMultilineHeadingsAndPreservesRangesAcrossMaterialsAndRestarts()
    {
        Database.Initialize();
        var repo = new StudyRepository(Database);
        var subject = repo.SaveSubject(null, "Management", null);
        const string definition = "Planning establishes objectives.";
        const string secondPage = "Additional text on the same topic.";
        var first = repo.AddMaterial(subject, new ImportedMaterial("Management.pdf", "PDF", null, [1, 2],
            [new(5, "Chapter 1:\r\nIntroduction to Management\r\n\r\nTopic 1: Meaning of\r\nPlanning\r\n\r\n" + definition),
             new(6, secondPage + "\r\n\r\nTopic 2: Control\r\nCompare outcomes against a plan."),
             new(7, "Unit 2: Decisions\n\n2.1 Types of Decisions\nChoose an option.")])).MaterialId;
        var fallback = repo.AddMaterial(subject, DocumentImporter.FromPastedText("Notes", "Unstructured notes contain complete sentences.")).MaterialId;

        var chapters = repo.ListChapters(subject);
        Assert.Equal(new[] { "Introduction to Management", "Decisions", "Unstructured material" }, chapters.Select(chapter => chapter.Title));
        Assert.Equal(new[] { "Meaning of Planning", "Control" }, chapters[0].Topics.Select(topic => topic.Title));
        Assert.Equal("Types of Decisions", Assert.Single(chapters[1].Topics).Title);
        var topic = chapters[0].Topics[0];
        Assert.Equal([new("Management.pdf", 5, definition), new("Management.pdf", 6, secondPage)], repo.ReadTopic(topic.Id));
        Assert.Contains(definition, repo.ReadPages(first)[0].Text);

        var draft = Assert.Single(chapters, chapter => chapter.MaterialId == fallback);
        Assert.True(draft.IsFallback);
        repo.RenameChapter(draft.Id, "Independent reading");
        repo.RenameTopic(draft.Topics[0].Id, "Original notes");
        var added = repo.AddTopic(draft.Id, "Extract", [new(0, 0, "Unstructured notes".Length)]);
        Database.Initialize();
        var reopened = new StudyRepository(Database);
        var updated = Assert.Single(reopened.ListChapters(subject), chapter => chapter.MaterialId == fallback);
        Assert.Equal("Independent reading", updated.Title);
        Assert.Equal(draft.Topics[0].Id, updated.Topics[0].Id);
        Assert.Equal("Original notes", updated.Topics[0].Title);
        Assert.Equal(added, updated.Topics[1].Id);
        Assert.Equal("Unstructured notes", Assert.Single(reopened.ReadTopic(added)).Text);
        Assert.Equal(topic.Id, reopened.ListChapters(subject)[0].Topics[0].Id);
    }

    [Fact]
    public void MigratesVersionThreeWithoutChangingMaterialChunkOrLearningIdentifiers()
    {
        using (var connection = Database.OpenConnection())
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = """
                CREATE TABLE app_settings(key TEXT PRIMARY KEY, value TEXT NOT NULL);
                INSERT INTO app_settings VALUES ('theme', 'saved');
                """ + AddStudyWorkspace.Sql + AddLearning.Sql + """
                INSERT INTO subjects VALUES (8, 'Existing', '', 'utc');
                INSERT INTO materials VALUES (12, 8, 'Existing.pdf', 'PDF', NULL, 'digest', X'AB', 'utc');
                INSERT INTO material_pages VALUES (12, 0, 9, 'Chapter 1: Before migration');
                INSERT INTO document_chunks VALUES (31, 12, 0, 9, 'Existing citation passage');
                INSERT INTO chat_sessions VALUES (9, 'Chat', 'utc');
                INSERT INTO learning_generations VALUES (10, 9, 'Summary', 'utc');
                INSERT INTO generation_sources VALUES (10, 's31', 'Existing.pdf', 9, 8, 12, NULL);
                INSERT INTO chat_messages VALUES (17, 9, 10, 'assistant', 'Saved summary', 'complete', 'utc');
                INSERT INTO summaries VALUES (18, 10, 'Saved summary', 'citation', 'utc');
                INSERT INTO question_sets VALUES (19, 10, 'Easy', 'utc');
                INSERT INTO questions VALUES (20, 19, 'Existing question?', 'EXISTING QUESTION',
                  '["A","B","C","D"]', 0, 'Explanation', 'Topic', 'Easy', 's31', 0);
                """;
            cmd.ExecuteNonQuery();
        }
        Database.Initialize();
        Database.Initialize();
        var repository = new StudyRepository(Database);
        Assert.Equal("Before migration", Assert.Single(repository.ListChapters(8)).Title);
        Assert.Equal(12L, Assert.Single(repository.ListMaterials(8)).Id);
        Assert.Equal(31L, Assert.Single(repository.Search(8, "citation")).ChunkId);
        var learning = new LearningRepository(Database);
        Assert.Equal(17L, Assert.Single(learning.Messages(9)).Id);
        Assert.Equal("Saved summary", learning.ReadSummary(18)?.Body);
        Assert.Equal(20L, Assert.Single(learning.ReadQuestions(19)).Id);
        Assert.Equal("Existing citation passage", Scalar("SELECT excerpt FROM generation_sources WHERE generation_id = 10;"));
        Assert.Equal("saved", Scalar("SELECT value FROM app_settings WHERE key = 'theme';"));
    }

    [Fact]
    public void MigratesVersionFourKeepingEditedOutlineAndPersonalNote()
    {
        using (var connection = Database.OpenConnection())
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = """
                CREATE TABLE app_settings(key TEXT PRIMARY KEY, value TEXT NOT NULL);
                """ + AddStudyWorkspace.Sql + AddLearning.Sql + AddStructuredStudy.Sql + """
                INSERT INTO subjects VALUES (8, 'Existing', '', 'utc');
                INSERT INTO materials VALUES (12, 8, 'Existing.pdf', 'PDF', NULL, 'digest', X'AB', 'utc', NULL, NULL);
                INSERT INTO material_pages VALUES (12, 0, 9, 'Source text');
                INSERT INTO study_outlines VALUES (12, 0, 1);
                INSERT INTO study_chapters VALUES (30, 12, 0, 'Edited chapter', 'Unit');
                INSERT INTO study_topics VALUES (40, 30, 12, 0, 'Edited topic');
                INSERT INTO study_topic_spans VALUES (40, 12, 0, 0, 0, 6);
                INSERT INTO study_topic_notes VALUES (40, 'Saved personal note', 'utc');
                """;
            cmd.ExecuteNonQuery();
        }

        Database.Initialize();
        Database.Initialize();
        var repository = new StudyRepository(Database);
        var chapter = Assert.Single(repository.ListChapters(8));
        Assert.Equal(30, chapter.Id);
        Assert.Equal("Unit 1 · Edited chapter", chapter.Heading);
        Assert.Equal(40, Assert.Single(chapter.Topics).Id);
        Assert.Equal("Topic 1 · Edited topic", chapter.Topics[0].Heading);
        Assert.Equal("Saved personal note", repository.ReadTopicNote(40));
        Assert.Equal(new StudySourceText("Existing.pdf", 9, "Source"), Assert.Single(repository.ReadTopic(40)));
        Assert.Equal(1L, Scalar("SELECT manually_edited FROM study_outlines WHERE material_id = 12;"));
        Assert.Null(Scalar("PRAGMA foreign_key_check;"));
    }

    [Fact]
    public async Task ReplacementSampleIsDetectedAndReusedWithoutClaimingANameCollision()
    {
        Database.Initialize();
        var repository = new StudyRepository(Database);
        var unrelated = repository.SaveSubject(null, BundledStudySample.LegacyName, BundledStudySample.LegacyRemarks);
        repository.AddMaterial(unrelated, DocumentImporter.FromPastedText("Private", "Unrelated study text."));
        var first = await BundledStudySample.OpenAsync(repository);
        Assert.NotEqual(unrelated, first.SubjectId);
        Assert.Equal(first, await BundledStudySample.OpenAsync(new StudyRepository(Database)));
        var chapters = repository.ListChapters(first.SubjectId);
        Assert.Equal(new[] { "Introduction to Management", "Decision Making" }, chapters.Select(chapter => chapter.Title));
        Assert.Equal(new[] { "Meaning of Management", "Functions of Management", "Types of Decisions" },
            chapters.SelectMany(chapter => chapter.Topics).Select(topic => topic.Title));
        var source = Assert.Single(repository.ReadTopic(chapters[1].Topics[0].Id));
        Assert.Equal(2, source.PageNumber);
        Assert.Equal(DocumentImporter.SampleName, source.Filename);
        Assert.Contains("Programmed decisions", source.Text);
        Assert.Single(repository.ListMaterials(first.SubjectId));
        Assert.Equal("Private", Assert.Single(repository.ListMaterials(unrelated)).Name);

        var export = Path.Combine(folder.FullName, "Export.pdf");
        await BundledStudySample.ExportAsync(export);
        var bytes = await File.ReadAllBytesAsync(export, TestContext.Current.CancellationToken);
        Assert.Equal("E8414F138FD1585A717621FA8112AF45ED32C575D87FD707AED1C29983449124",
            Convert.ToHexString(SHA256.HashData(bytes)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LegacySampleUpgradesInPlaceWithoutDiscardingTheOlderMaterial(bool registered)
    {
        Database.Initialize();
        var repository = new StudyRepository(Database);
        var legacy = repository.SaveSubject(null, BundledStudySample.LegacyName, BundledStudySample.LegacyRemarks);
        var legacyMaterial = repository.AddMaterial(legacy,
            new ImportedMaterial(DocumentImporter.SampleName, "PDF", null, [1], [new(1, "Legacy fixture.")])).MaterialId;
        using (var connection = Database.OpenConnection())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "UPDATE materials SET sha256 = $digest WHERE id = $material;";
            command.Parameters.AddWithValue("$digest", BundledStudySample.LegacyDigest);
            command.Parameters.AddWithValue("$material", legacyMaterial);
            command.ExecuteNonQuery();
            if (registered)
            {
                command.CommandText = "INSERT INTO bundled_samples VALUES ($key, 1, $subject, $material);";
                command.Parameters.AddWithValue("$key", BundledStudySample.Key);
                command.Parameters.AddWithValue("$subject", legacy);
                command.ExecuteNonQuery();
            }
        }
        var updated = await BundledStudySample.OpenAsync(repository);
        Assert.Equal(legacy, updated.SubjectId);
        Assert.NotEqual(legacyMaterial, updated.MaterialId);
        Assert.Equal(updated, await BundledStudySample.OpenAsync(repository));
        Assert.Equal(2, repository.ListMaterials(legacy).Count);
        var chapters = repository.ListChapters(legacy);
        Assert.Equal(2, chapters.Count);
        Assert.All(chapters, chapter => Assert.Equal(updated.MaterialId, chapter.MaterialId));
        Assert.Equal(3, chapters.Sum(chapter => chapter.Topics.Count));
        Assert.True(Assert.Single(repository.ListMaterials(legacy), material => material.Id == legacyMaterial).IsLegacySample);
        Assert.Equal("Legacy fixture.", Assert.Single(repository.ReadPages(legacyMaterial)).Text);
        Assert.Equal(2, Assert.Single(repository.ListSubjects()).ChapterCount);
    }

    [Fact]
    public async Task RemovalExcludesActiveRetrievalAndConfirmedCopyDeletionPreservesHistoryAndExternalFile()
    {
        Database.Initialize();
        var repository = new StudyRepository(Database);
        var learning = new LearningRepository(Database);
        var subject = repository.SaveSubject(null, "Private", null);
        var external = Path.Combine(folder.FullName, "Outside.txt");
        await File.WriteAllTextAsync(external, "A retained citation excerpt.", TestContext.Current.CancellationToken);
        var original = await DocumentImporter.FromFileAsync(external);
        var material = repository.AddMaterial(subject, original).MaterialId;
        var session = learning.CreateSession();
        learning.AttachMaterials(session, [material]);
        var passage = Assert.Single(learning.Retrieve(session, "citation", false));
        var turn = learning.BeginTurn(session, LearningAction.Summary, "Summarize", [passage]);
        learning.CompleteSummary(turn, "A short summary", "[1] Outside.txt");

        Assert.True(repository.RemoveFromSubject(subject, material));
        Assert.Equal((long)original.ManagedCopy.Length, Scalar("SELECT length(managed_copy) FROM materials;"));
        Assert.Empty(repository.ListMaterials(subject));
        Assert.Empty(repository.ListChapters(subject));
        Assert.Empty(repository.Search(subject, "citation"));
        Assert.Empty(learning.SubjectMaterials());
        Assert.Empty(learning.Attachments(session));
        Assert.Empty(learning.Retrieve(session, "citation", false));
        Assert.Empty(learning.Retrieve(session, "", true));
        Assert.Empty(learning.RecentMessages(session));
        Assert.True(learning.HasRemovedSource(session, turn.MessageId));
        Assert.Throws<InvalidOperationException>(() => repository.DeleteStoredCopy(subject, material, confirmed: false));
        Assert.True(repository.DeleteStoredCopy(subject, material, confirmed: true));
        Assert.False(repository.DeleteStoredCopy(subject, material, confirmed: true));
        Assert.Equal(0L, Scalar("SELECT length(managed_copy) FROM materials;"));
        Assert.Equal(passage.Key, Scalar("SELECT source_key FROM generation_sources;"));
        Assert.Equal("A retained citation excerpt.", Scalar("SELECT excerpt FROM generation_sources;"));
        Assert.Equal("A short summary", learning.ReadSummary(Assert.Single(learning.SavedItems()).Id)?.Body);
        Assert.Equal(2, learning.Messages(session).Count);
        Assert.Equal(original.ManagedCopy, await File.ReadAllBytesAsync(external, TestContext.Current.CancellationToken));
    }

    private object? Scalar(string sql)
    {
        using var connection = Database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    public void Dispose() => folder.Delete(recursive: true);
}
