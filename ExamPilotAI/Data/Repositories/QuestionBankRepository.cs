using System.Text.Json;
using ExamPilotAI.Models;
using Microsoft.Data.Sqlite;
using static ExamPilotAI.Data.Repositories.StudyRepository;

namespace ExamPilotAI.Data.Repositories;

public sealed class QuestionBankRepository(StudyDatabase database)
{
    private sealed record TopicSource(long TopicId, string Title, int? Page, string Text);

    public IReadOnlyList<BankQuestion> List()
    {
        using var connection = database.OpenConnection();
        using var query = Sql(connection, null, """
            SELECT q.id, q.set_id, q.normalized_question, q.question, q.options, q.correct_index, q.explanation,
                q.difficulty, q.topic, src.name, src.page_number, src.excerpt, s.id, s.name, m.id,
                q.flagged, (m.id IS NOT NULL AND m.removed_utc IS NULL) OR d.id IS NOT NULL, b.question_id IS NOT NULL
            FROM questions q JOIN question_sets qs ON qs.id = q.set_id
            JOIN generation_sources src ON src.generation_id = qs.generation_id AND src.source_key = q.source_key
            LEFT JOIN subjects s ON s.id = src.subject_id LEFT JOIN materials m ON m.id = src.material_id
            LEFT JOIN learning_documents d ON d.id = src.document_id LEFT JOIN bookmarks b ON b.question_id = q.id
            ORDER BY q.set_id DESC, q.id;
            """);
        var records = new List<(BankQuestion Question, long? Material, string ModelTopic)>();
        using (var rows = query.ExecuteReader())
            while (rows.Read())
            {
                var question = new BankQuestion(rows.GetInt64(0), rows.GetInt64(1), rows.GetString(2), rows.GetString(3),
                    DecodeOptions(rows.GetString(4)), rows.GetInt32(5), rows.GetString(6), "Unmapped topic",
                    rows.GetString(7), rows.GetString(9), rows.IsDBNull(10) ? null : rows.GetInt32(10), Text(rows, 11),
                    Id(rows, 12), Text(rows, 13) ?? "Unassigned source", null, rows.GetBoolean(15), rows.GetBoolean(16), rows.GetBoolean(17));
                records.Add((question, Id(rows, 14), rows.GetString(8)));
            }

        var sourceCache = new Dictionary<long, IReadOnlyList<TopicSource>>();
        return records.Select(record =>
        {
            var question = record.Question;
            if (!question.SourceAvailable || question.SubjectId is null || record.Material is not long material)
                return question;
            if (!sourceCache.TryGetValue(material, out var sources))
                sourceCache[material] = sources = ReadTopicSources(connection, material, question.SubjectId.Value);
            var matches = sources.Where(source => Matches(source, record.ModelTopic, question.Page, question.Excerpt))
                .DistinctBy(source => source.TopicId).Take(2).ToArray();
            return matches.Length == 1 ? question with { TopicId = matches[0].TopicId, TopicLabel = matches[0].Title } : question;
        }).ToArray();
    }

    public bool ToggleBookmark(long questionId)
    {
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var delete = Sql(connection, transaction, "DELETE FROM bookmarks WHERE question_id = $id;", ("$id", questionId));
        var bookmarked = delete.ExecuteNonQuery() == 0;
        if (bookmarked)
        {
            using var insert = Sql(connection, transaction, """
                INSERT INTO bookmarks(question_id, created_utc)
                SELECT id, $utc FROM questions WHERE id = $id;
                """, ("$id", questionId), ("$utc", DateTimeOffset.UtcNow.ToString("O")));
            bookmarked = insert.ExecuteNonQuery() == 1;
        }
        transaction.Commit();
        return bookmarked;
    }

    internal IReadOnlySet<long> BookmarkIds()
    {
        using var connection = database.OpenConnection();
        using var query = Sql(connection, null, "SELECT question_id FROM bookmarks;");
        using var rows = query.ExecuteReader();
        var ids = new HashSet<long>();
        while (rows.Read())
            ids.Add(rows.GetInt64(0));
        return ids;
    }

    private static List<TopicSource> ReadTopicSources(SqliteConnection connection, long material, long subject)
    {
        using var query = Sql(connection, null, """
            SELECT t.id, t.title, p.page_number, p.text, r.start_offset, r.length
            FROM study_topic_spans r
            JOIN study_topics t ON t.id = r.topic_id JOIN study_chapters c ON c.id = t.chapter_id
            JOIN material_pages p ON p.material_id = r.material_id AND p.position = r.page_position
            LEFT JOIN materials parent ON parent.id = c.material_id
            WHERE r.material_id = $material AND c.subject_id = $subject AND parent.removed_utc IS NULL;
            """, ("$material", material), ("$subject", subject));
        using var rows = query.ExecuteReader();
        var result = new List<TopicSource>();
        while (rows.Read())
        {
            var page = rows.GetString(3);
            var start = rows.GetInt32(4);
            var length = rows.GetInt32(5);
            if (start >= 0 && length > 0 && start <= page.Length - length)
                result.Add(new(rows.GetInt64(0), rows.GetString(1), rows.IsDBNull(2) ? null : rows.GetInt32(2),
                    page.Substring(start, length)));
        }
        return result;
    }

    private static bool Matches(TopicSource source, string topic, int? page, string? excerpt)
    {
        if (!string.Equals(source.Title.Trim(), topic.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        if (page.HasValue && source.Page != page)
            return false;
        if (string.IsNullOrWhiteSpace(excerpt))
            return page.HasValue;
        var evidence = excerpt.Trim();
        var span = source.Text.Trim();
        return span.Contains(evidence, StringComparison.Ordinal) || (span.Length >= 24 && evidence.Contains(span, StringComparison.Ordinal));
    }

    internal static string[] DecodeOptions(string value)
    {
        try { return JsonSerializer.Deserialize<string[]>(value) ?? []; }
        catch (JsonException) { return []; }
    }

    internal static long? Id(SqliteDataReader row, int index) => row.IsDBNull(index) ? null : row.GetInt64(index);
    internal static string? Text(SqliteDataReader row, int index) => row.IsDBNull(index) ? null : row.GetString(index);
}
