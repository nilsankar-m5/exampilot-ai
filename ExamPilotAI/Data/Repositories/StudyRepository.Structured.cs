using ExamPilotAI.Models;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Study;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.Data.Repositories;

public sealed partial class StudyRepository
{
    public IReadOnlyList<StudyChapter> ListChapters(long subjectId)
    {
        EnsureSubjectOutlines(subjectId);
        using var connection = database.OpenConnection();
        using var command = Sql(connection, null, """
            SELECT c.id, c.material_id, m.name, c.title, c.kind, COALESCE(o.is_fallback, 0), t.id, t.title
            FROM study_chapters c LEFT JOIN materials m ON m.id = c.material_id
            LEFT JOIN study_outlines o ON o.material_id = m.id
            LEFT JOIN study_topics t ON t.chapter_id = c.id
            WHERE c.subject_id = $subject AND m.removed_utc IS NULL AND NOT EXISTS (
                SELECT 1 FROM bundled_samples b WHERE b.subject_id = c.subject_id AND b.material_id <> m.id AND m.sha256 = $legacy)
            ORDER BY EXISTS (SELECT 1 FROM bundled_samples b WHERE b.subject_id = c.subject_id AND b.material_id = m.id) DESC,
                     m.id IS NULL, m.id, c.position, t.position;
            """, ("$subject", subjectId), ("$legacy", BundledStudySample.LegacyDigest));
        using var rows = command.ExecuteReader();
        var chapters = new List<StudyChapter>();
        var topics = new List<StudyTopic>();
        while (rows.Read())
        {
            var id = rows.GetInt64(0);
            if (chapters.Count == 0 || chapters[^1].Id != id)
            {
                topics = [];
                chapters.Add(new(id, rows.IsDBNull(1) ? null : rows.GetInt64(1),
                    rows.IsDBNull(2) ? null : rows.GetString(2), rows.GetString(3),
                    rows.GetString(4), rows.GetBoolean(5), topics, chapters.Count + 1));
            }
            if (!rows.IsDBNull(6))
                topics.Add(new(rows.GetInt64(6), rows.GetString(7), topics.Count + 1));
        }
        return chapters;
    }

    public IReadOnlyList<StudySourceText> ReadTopic(long topicId) =>
        ReadTopicSources(topicId).Select(part => part.Source).ToArray();

    internal IReadOnlyList<(long MaterialId, StudySourceText Source)> ReadTopicSources(long topicId)
    {
        using var connection = database.OpenConnection();
        using var command = Sql(connection, null, """
            SELECT m.name, p.page_number, p.text, r.start_offset, r.length, m.id
            FROM study_topic_spans r JOIN materials m ON m.id = r.material_id
            JOIN material_pages p ON p.material_id = r.material_id AND p.position = r.page_position
            JOIN study_topics t ON t.id = r.topic_id JOIN study_chapters c ON c.id = t.chapter_id
            LEFT JOIN materials parent ON parent.id = c.material_id
            WHERE r.topic_id = $id AND m.removed_utc IS NULL AND parent.removed_utc IS NULL ORDER BY r.position;
            """, ("$id", topicId));
        using var rows = command.ExecuteReader();
        var parts = new List<(long MaterialId, StudySourceText Source)>();
        while (rows.Read())
            parts.Add((rows.GetInt64(5), new(rows.GetString(0), rows.IsDBNull(1) ? null : rows.GetInt32(1),
                rows.GetString(2).Substring(rows.GetInt32(3), rows.GetInt32(4)))));
        return parts;
    }

    public void RenameChapter(long id, string title) => RenameOutlineItem(id, title, """
        UPDATE study_chapters SET title = $title WHERE id = $id AND
            NOT EXISTS (SELECT 1 FROM materials WHERE id = study_chapters.material_id AND removed_utc IS NOT NULL)
        RETURNING COALESCE(material_id, 0);
        """);

    public void RenameTopic(long id, string title) => RenameOutlineItem(id, title, """
        UPDATE study_topics SET title = $title WHERE id = $id AND NOT EXISTS (
            SELECT 1 FROM study_chapters c JOIN materials m ON m.id = c.material_id
            WHERE c.id = study_topics.chapter_id AND m.removed_utc IS NOT NULL)
        RETURNING COALESCE((SELECT c.material_id FROM study_chapters c WHERE c.id = chapter_id), 0);
        """);

    private void RenameOutlineItem(long id, string title, string update)
    {
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = Sql(connection, transaction, update, ("$id", id), ("$title", ValidateTitle(title)));
        if (command.ExecuteScalar() is not long materialId)
            throw new InvalidOperationException("This outline entry is no longer active.");
        if (materialId != 0)
            MarkEdited(connection, transaction, materialId);
        transaction.Commit();
    }

    public long AddChapter(long subjectId, string title)
    {
        using var connection = database.OpenConnection();
        using var command = Sql(connection, null, """
            INSERT INTO study_chapters(subject_id, position, title, kind)
            SELECT $subject, COALESCE(MAX(position), -1) + 1, $title, 'Chapter'
            FROM study_chapters WHERE subject_id = $subject AND material_id IS NULL RETURNING id;
            """, ("$subject", subjectId), ("$title", ValidateTitle(title)));
        return (long)command.ExecuteScalar()!;
    }

    public long AddTopic(long chapterId, string title, IReadOnlyList<StudySourceSpan> spans, long? sourceMaterialId = null)
    {
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var chapter = Sql(connection, transaction, """
            SELECT c.subject_id, c.material_id, COALESCE(MAX(t.position), -1) + 1 FROM study_chapters c
            LEFT JOIN materials m ON m.id = c.material_id LEFT JOIN study_topics t ON t.chapter_id = c.id
            WHERE c.id = $chapter AND m.removed_utc IS NULL GROUP BY c.id;
            """, ("$chapter", chapterId));
        long subjectId;
        long? chapterMaterial;
        int position;
        using (var rows = chapter.ExecuteReader())
        {
            if (!rows.Read())
                throw new InvalidOperationException("This chapter is no longer active.");
            subjectId = rows.GetInt64(0);
            chapterMaterial = rows.IsDBNull(1) ? null : rows.GetInt64(1);
            position = rows.GetInt32(2);
        }

        var materialId = sourceMaterialId ?? chapterMaterial;
        foreach (var span in spans)
        {
            using var page = Sql(connection, transaction, """
                SELECT p.text FROM material_pages p JOIN materials m ON m.id = p.material_id
                WHERE p.material_id = $material AND p.position = $page AND m.subject_id = $subject AND m.removed_utc IS NULL;
                """, ("$material", materialId), ("$page", span.PagePosition), ("$subject", subjectId));
            if (page.ExecuteScalar() is not string text || span.StartOffset < 0 || span.Length <= 0 ||
                span.StartOffset > text.Length - span.Length ||
                char.IsLowSurrogate(text[span.StartOffset]) ||
                char.IsHighSurrogate(text[span.StartOffset + span.Length - 1]))
                throw new ArgumentException("A selected text range is outside its source page or splits a character.");
        }

        var id = InsertTopic(connection, transaction, chapterId, materialId, position, ValidateTitle(title), spans);
        if (chapterMaterial is long material)
            MarkEdited(connection, transaction, material);
        transaction.Commit();
        return id;
    }

    public void DeleteChapter(long subjectId, long chapterId) => DeleteOutlineItem(subjectId, chapterId,
        "DELETE FROM study_chapters WHERE id = $id AND subject_id = $subject RETURNING COALESCE(material_id, 0);");

    public void DeleteTopic(long subjectId, long topicId) => DeleteOutlineItem(subjectId, topicId, """
        DELETE FROM study_topics WHERE id = $id AND chapter_id IN (SELECT id FROM study_chapters WHERE subject_id = $subject)
        RETURNING COALESCE((SELECT c.material_id FROM study_chapters c WHERE c.id = chapter_id), 0);
        """);

    private void DeleteOutlineItem(long subjectId, long id, string sql)
    {
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = Sql(connection, transaction, sql, ("$subject", subjectId), ("$id", id));
        if (command.ExecuteScalar() is long material && material != 0)
            MarkEdited(connection, transaction, material);
        transaction.Commit();
    }

    public string ReadTopicNote(long topicId)
    {
        using var connection = database.OpenConnection();
        using var command = Sql(connection, null, "SELECT body FROM study_topic_notes WHERE topic_id = $id;", ("$id", topicId));
        return command.ExecuteScalar() as string ?? "";
    }

    public void SaveTopicNote(long topicId, string body)
    {
        if (body.Length > 20000)
            throw new ArgumentException("Keep notes to 20,000 characters or fewer.");
        using var connection = database.OpenConnection();
        using var command = Sql(connection, null, """
            INSERT INTO study_topic_notes(topic_id, body, updated_utc) VALUES ($id, $body, $utc)
            ON CONFLICT(topic_id) DO UPDATE SET body = excluded.body, updated_utc = excluded.updated_utc;
            """, ("$id", topicId), ("$body", body), ("$utc", UtcNow()));
        command.ExecuteNonQuery();
    }

    public bool RemoveFromSubject(long subjectId, long materialId) =>
        SetRemovalState(subjectId, materialId, deleteCopy: false);

    public bool DeleteStoredCopy(long subjectId, long materialId, bool confirmed)
    {
        if (!confirmed)
            throw new InvalidOperationException("Confirm deletion of the application-managed copy first.");
        return SetRemovalState(subjectId, materialId, deleteCopy: true);
    }

    private bool SetRemovalState(long subjectId, long materialId, bool deleteCopy)
    {
        using var connection = database.OpenConnection();
        var sql = deleteCopy
            ? """
              UPDATE materials SET removed_utc = COALESCE(removed_utc, $utc), copy_deleted_utc = $utc, managed_copy = X''
              WHERE subject_id = $subject AND id = $id AND copy_deleted_utc IS NULL;
              """
            : """
              UPDATE materials SET removed_utc = $utc
              WHERE subject_id = $subject AND id = $id AND removed_utc IS NULL;
              """;
        using var command = Sql(connection, null, sql, ("$utc", UtcNow()), ("$subject", subjectId), ("$id", materialId));
        return command.ExecuteNonQuery() == 1;
    }

    private void EnsureSubjectOutlines(long? subjectId)
    {
        using var connection = database.OpenConnection();
        using var pending = Sql(connection, null, """
            SELECT m.id FROM materials m LEFT JOIN study_outlines o ON o.material_id = m.id
            WHERE ($subject IS NULL OR m.subject_id = $subject) AND m.removed_utc IS NULL AND o.material_id IS NULL ORDER BY m.id;
            """, ("$subject", subjectId));
        var ids = new List<long>();
        using (var rows = pending.ExecuteReader())
            while (rows.Read())
                ids.Add(rows.GetInt64(0));

        foreach (var id in ids)
        {
            var pages = ReadPages(id);
            if (pages.Count == 0)
                continue;
            var outline = StudyOutlineParser.Parse(pages);
            using var transaction = connection.BeginTransaction(deferred: false);
            InsertOutline(connection, transaction, id, outline);
            transaction.Commit();
        }
    }

    internal static void InsertOutline(SqliteConnection connection, SqliteTransaction transaction, long material, OutlineDraft outline)
    {
        using var header = Sql(connection, transaction, """
            INSERT INTO study_outlines(material_id, is_fallback) SELECT id, $fallback FROM materials
            WHERE id = $material AND removed_utc IS NULL ON CONFLICT(material_id) DO NOTHING;
            """, ("$material", material), ("$fallback", outline.IsFallback));
        if (header.ExecuteNonQuery() == 0)
            return;

        for (var position = 0; position < outline.Chapters.Count; position++)
        {
            var chapter = outline.Chapters[position];
            using var command = Sql(connection, transaction, """
                INSERT INTO study_chapters(subject_id, material_id, position, title, kind)
                SELECT subject_id, id, $position, $title, $kind FROM materials WHERE id = $material RETURNING id;
                """, ("$material", material), ("$position", position), ("$title", chapter.Title), ("$kind", chapter.Kind));
            var id = (long)command.ExecuteScalar()!;
            for (var topicPosition = 0; topicPosition < chapter.Topics.Count; topicPosition++)
            {
                var topic = chapter.Topics[topicPosition];
                InsertTopic(connection, transaction, id, material, topicPosition, topic.Title, topic.Spans);
            }
        }
    }

    private static long InsertTopic(SqliteConnection connection, SqliteTransaction transaction,
        long chapter, long? material, int position, string title, IReadOnlyList<StudySourceSpan> spans)
    {
        using var topic = Sql(connection, transaction, """
            INSERT INTO study_topics(chapter_id, position, title)
            VALUES ($chapter, $position, $title) RETURNING id;
            """, ("$chapter", chapter), ("$position", position), ("$title", title));
        var id = (long)topic.ExecuteScalar()!;
        for (var index = 0; index < spans.Count; index++)
        {
            var span = spans[index];
            using var command = Sql(connection, transaction, """
                INSERT INTO study_topic_spans(topic_id, material_id, position, page_position, start_offset, length)
                VALUES ($topic, $material, $position, $page, $offset, $length);
                """, ("$topic", id), ("$material", material), ("$position", index), ("$page", span.PagePosition),
                ("$offset", span.StartOffset), ("$length", span.Length));
            command.ExecuteNonQuery();
        }
        return id;
    }

    private static void MarkEdited(SqliteConnection connection, SqliteTransaction transaction, long material)
    {
        using var command = Sql(connection, transaction, """
            UPDATE study_outlines SET manually_edited = 1 WHERE material_id = $material;
            """, ("$material", material));
        command.ExecuteNonQuery();
    }

    private static string ValidateTitle(string title)
    {
        title = title.Trim();
        return title.Length is > 0 and <= 160 ? title : throw new ArgumentException("Enter a title of 1 to 160 characters.");
    }

    internal static SqliteCommand Sql(SqliteConnection connection, SqliteTransaction? transaction, string sql,
        params (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }
}
