using ExamPilotAI.Models;
using ExamPilotAI.Services.Study;
using Microsoft.Data.Sqlite;
using static ExamPilotAI.Data.Repositories.StudyRepository;

namespace ExamPilotAI.Data.Repositories;

public sealed class OfflinePracticeRepository(StudyDatabase database, StudyRepository study)
{
    public IReadOnlyList<OfflinePracticeItem> List(long subjectId, long? chapterId, long? topicId, OfflinePracticeMode mode)
    {
        using var connection = database.OpenConnection();
        return List(connection, null, subjectId, chapterId, topicId, mode);
    }

    private static IReadOnlyList<OfflinePracticeItem> List(SqliteConnection connection, SqliteTransaction? transaction,
        long subjectId, long? chapterId, long? topicId, OfflinePracticeMode mode)
    {
        using var query = Sql(connection, transaction, """
            SELECT i.id, i.mode, i.prompt, i.answer, i.reviewed, i.chapter_id, i.topic_id, i.filename, i.page, i.excerpt
            FROM offline_practice_items i LEFT JOIN materials m ON m.id = i.source_material_id
            WHERE i.subject_id = $subject AND ($chapter IS NULL OR i.chapter_id = $chapter)
                AND ($topic IS NULL OR i.topic_id = $topic) AND i.mode = $mode AND m.removed_utc IS NULL ORDER BY i.id;
            """, ("$subject", subjectId), ("$chapter", chapterId), ("$topic", topicId), ("$mode", (int)mode));
        using var rows = query.ExecuteReader();
        var items = new List<OfflinePracticeItem>();
        while (rows.Read())
            items.Add(new(rows.GetInt64(0), (OfflinePracticeMode)rows.GetInt32(1), rows.GetString(2), rows.GetString(3),
                rows.GetBoolean(4), rows.IsDBNull(5) ? null : rows.GetInt64(5), rows.IsDBNull(6) ? null : rows.GetInt64(6),
                rows.GetString(7), rows.IsDBNull(8) ? null : rows.GetInt32(8), rows.GetString(9)));
        return items;
    }

    public IReadOnlyList<OfflinePracticeItem> LoadOrGenerate(long subjectId, long? chapterId, long? topicId, OfflinePracticeMode mode)
    {
        var saved = List(subjectId, chapterId, topicId, mode);
        if (saved.Count > 0 || chapterId is not long chapter)
            return saved;

        var scope = new PracticeScope(subjectId, chapter, topicId);
        var drafts = OfflinePracticeGenerator.Generate(Sources(scope), mode);
        if (drafts.Count == 0)
            return saved;

        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        saved = List(connection, transaction, subjectId, chapterId, topicId, mode);
        if (saved.Count == 0)
        {
            InsertDrafts(connection, transaction, scope, drafts);
            saved = List(connection, transaction, subjectId, chapterId, topicId, mode);
        }
        transaction.Commit();
        return saved;
    }

    public IReadOnlyList<PracticePassage> Sources(PracticeScope scope)
    {
        var chapter = study.ListChapters(scope.SubjectId).SingleOrDefault(chapter => chapter.Id == scope.ChapterId)
            ?? throw new InvalidOperationException("This chapter is no longer active.");
        var topics = scope.TopicId is long topicId
            ? chapter.Topics.Where(topic => topic.Id == topicId).ToArray()
            : chapter.Topics;
        if (scope.TopicId.HasValue && topics.Count == 0)
            throw new InvalidOperationException("This topic is no longer active.");
        return topics.SelectMany(topic => study.ReadTopicSources(topic.Id)
            .Select(part => new PracticePassage(topic.Id, topic.Title, part.Source.Filename, part.Source.PageNumber,
                part.Source.Text, part.MaterialId))).ToArray();
    }

    public (int Candidates, int Saved) Generate(PracticeScope scope, OfflinePracticeMode mode)
    {
        var drafts = OfflinePracticeGenerator.Generate(Sources(scope), mode);
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        var saved = InsertDrafts(connection, transaction, scope, drafts);
        transaction.Commit();
        return (drafts.Count, saved);
    }

    private static int InsertDrafts(SqliteConnection connection, SqliteTransaction transaction, PracticeScope scope,
        IReadOnlyList<PracticeDraft> drafts)
    {
        var saved = 0;
        foreach (var draft in drafts)
            saved += Insert(connection, transaction, scope, draft, reviewed: false,
                generationKey: OfflinePracticeGenerator.Key(draft.Prompt));
        return saved;
    }

    public void Add(PracticeScope scope, PracticeDraft draft)
    {
        var prompt = draft.Prompt.Trim();
        var answer = draft.Answer.Trim();
        var excerpt = draft.Excerpt.Trim();
        Validate(draft.Mode, prompt, answer, excerpt);
        if (!Sources(scope).Any(source => source.TopicId == draft.Source.TopicId && source.MaterialId == draft.Source.MaterialId &&
            source.Filename == draft.Source.Filename &&
            source.Page == draft.Source.Page && source.Text.Contains(excerpt, StringComparison.Ordinal)))
            throw new ArgumentException("Copy the supporting excerpt exactly from the chosen source.");
        using var connection = database.OpenConnection();
        if (Insert(connection, null, scope, draft with { Prompt = prompt, Answer = answer, Excerpt = excerpt }, reviewed: true) == 0)
            throw Duplicate();
    }

    public void Edit(long subjectId, OfflinePracticeItem item, string prompt, string answer)
    {
        prompt = prompt.Trim();
        answer = answer.Trim();
        Validate(item.Mode, prompt, answer, item.Excerpt);
        using var connection = database.OpenConnection();
        using var update = Sql(connection, null, """
            UPDATE offline_practice_items SET prompt = $prompt, prompt_key = $key, answer = $answer, reviewed = 1
            WHERE subject_id = $subject AND id = $id;
            """, ("$subject", subjectId), ("$id", item.Id), ("$prompt", prompt), ("$answer", answer),
            ("$key", OfflinePracticeGenerator.Key(prompt)));
        try { update.ExecuteNonQuery(); }
        catch (SqliteException error) when (error.SqliteExtendedErrorCode == 2067) { throw Duplicate(); }
    }

    public void Review(long subjectId, long id) => UpdateItem(subjectId, id,
        "UPDATE offline_practice_items SET reviewed = 1 WHERE subject_id = $subject AND id = $id;");

    public void Delete(long subjectId, long id)
    {
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var delete = Sql(connection, transaction, """
            INSERT INTO offline_practice_dismissals(subject_id, chapter_id, topic_id, mode, generation_key)
            SELECT subject_id, chapter_id, topic_id, mode, generation_key FROM offline_practice_items
            WHERE id = $id AND subject_id = $subject AND generation_key IS NOT NULL
                AND chapter_id IS NOT NULL AND topic_id IS NOT NULL
            ON CONFLICT DO NOTHING;
            DELETE FROM offline_practice_items WHERE id = $id AND subject_id = $subject;
            """, ("$subject", subjectId), ("$id", id));
        delete.ExecuteNonQuery();
        transaction.Commit();
    }

    private void UpdateItem(long subjectId, long id, string query)
    {
        using var connection = database.OpenConnection();
        using var update = Sql(connection, null, query, ("$subject", subjectId), ("$id", id));
        update.ExecuteNonQuery();
    }

    private static int Insert(SqliteConnection connection, SqliteTransaction? transaction, PracticeScope scope,
        PracticeDraft draft, bool reviewed, string? generationKey = null)
    {
        using var insert = Sql(connection, transaction, """
            INSERT INTO offline_practice_items(subject_id, chapter_id, topic_id, source_material_id, mode, prompt, prompt_key, answer,
                reviewed, generation_key, filename, page, excerpt, created_utc)
            SELECT $subject, c.id, t.id, m.id, $mode, $prompt, $key, $answer, $reviewed, $origin, $file, $page, $excerpt, $utc
            FROM study_topics t JOIN study_chapters c ON c.id = t.chapter_id
            JOIN materials m ON m.id = $source AND m.subject_id = c.subject_id AND m.removed_utc IS NULL
            WHERE t.id = $topic AND c.id = $chapter AND c.subject_id = $subject
                AND NOT EXISTS (
                    SELECT 1 FROM offline_practice_dismissals d WHERE d.subject_id = $subject AND d.chapter_id = $chapter
                        AND d.topic_id = $topic AND d.mode = $mode AND d.generation_key = $origin
                )
            ON CONFLICT DO NOTHING;
            """, ("$subject", scope.SubjectId), ("$chapter", scope.ChapterId), ("$topic", draft.Source.TopicId), ("$source", draft.Source.MaterialId),
            ("$mode", (int)draft.Mode), ("$prompt", draft.Prompt), ("$key", OfflinePracticeGenerator.Key(draft.Prompt)),
            ("$answer", draft.Answer), ("$reviewed", reviewed), ("$origin", generationKey), ("$file", draft.Source.Filename),
            ("$page", draft.Source.Page), ("$excerpt", draft.Excerpt), ("$utc", DateTimeOffset.UtcNow.ToString("O")));
        return insert.ExecuteNonQuery();
    }

    private static void Validate(OfflinePracticeMode mode, string prompt, string answer, string excerpt)
    {
        if (!Enum.IsDefined(mode) || prompt.Length is 0 or > 600 || answer.Length is 0 or > 500 || excerpt.Length is 0 or > 1200)
            throw new ArgumentException("Enter a prompt, an answer and an excerpt within the field limits.");
        if (mode == OfflinePracticeMode.Cloze &&
            (prompt.Split(OfflinePracticeGenerator.Blank, StringSplitOptions.None).Length != 2 ||
            !OfflinePracticeGenerator.Key(excerpt).Contains(
                OfflinePracticeGenerator.Key(prompt.Replace(OfflinePracticeGenerator.Blank, answer, StringComparison.Ordinal)), StringComparison.Ordinal)))
            throw new ArgumentException("Use one ____ blank. The completed sentence must match the excerpt.");
        if (!OfflinePracticeGenerator.Key(excerpt).Contains(OfflinePracticeGenerator.Key(answer), StringComparison.Ordinal))
            throw new ArgumentException("Use an answer that appears in the supporting excerpt.");
    }

    private static ArgumentException Duplicate() => new("A practice item with this prompt already exists in the topic.");
}
