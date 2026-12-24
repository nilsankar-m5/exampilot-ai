using System.Globalization;
using System.Text.Json;
using ExamPilotAI.Models;
using Microsoft.Data.Sqlite;
using static ExamPilotAI.Data.Repositories.QuestionBankRepository;
using static ExamPilotAI.Data.Repositories.StudyRepository;

namespace ExamPilotAI.Data.Repositories;

public sealed class PracticeRepository(StudyDatabase database)
{
    private const string AnswerColumns = """
        a.position, a.question_id, a.question_key, a.prompt, a.options, a.correct_index, a.selected_index,
        a.explanation, a.filename, a.page, a.excerpt, a.subject_scope_id, a.topic_scope_id, a.subject_label, a.topic_label
        """;

    public ScoredAttempt? Draft() => ReadAttempts("s.state = 'draft'").SingleOrDefault();

    public ScoredAttempt? Read(long id) => ReadAttempts("s.id = $id", ("$id", id)).SingleOrDefault();

    public IReadOnlyList<ScoredAttempt> History() => ReadAttempts("s.state = 'complete'");

    public ScoredAttempt Start(string label, IReadOnlyList<BankQuestion> questions, DateTimeOffset started)
    {
        if (questions.Count == 0 || questions.Any(question => !question.CanPractise) ||
            questions.Select(question => question.Id).Distinct().Count() != questions.Count)
            throw new ArgumentException("Select available questions to start practice.");
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var insert = Sql(connection, transaction, """
            INSERT INTO practice_sessions(label, started_utc, state) VALUES ($label, $start, 'draft') RETURNING id;
            """, ("$label", label), ("$start", started.ToUniversalTime().ToString("O")));
        var id = (long)insert.ExecuteScalar()!;
        for (var position = 0; position < questions.Count; position++)
        {
            var q = questions[position];
            var subjectScope = FindScope(connection, transaction, q.SubjectId, null, q.SubjectLabel);
            var topicScope = q.TopicId.HasValue ? FindScope(connection, transaction, q.SubjectId, q.TopicId, q.TopicLabel) : null;
            using var answer = Sql(connection, transaction, """
                INSERT INTO practice_answers(session_id, position, question_id, question_key, prompt, options, correct_index,
                    explanation, filename, page, excerpt, subject_scope_id, topic_scope_id, subject_label, topic_label)
                SELECT $session, $position, q.id, $key, $prompt, $options, $correct, $explanation, $file, $page, $excerpt,
                    $subject_scope, $topic_scope, $subject_label, $topic_label
                FROM questions q JOIN question_sets qs ON qs.id = q.set_id
                JOIN generation_sources src ON src.generation_id = qs.generation_id AND src.source_key = q.source_key
                LEFT JOIN materials m ON m.id = src.material_id LEFT JOIN learning_documents d ON d.id = src.document_id
                WHERE q.id = $question AND q.normalized_question = $key AND q.flagged = 0
                    AND ((m.id IS NOT NULL AND m.removed_utc IS NULL) OR d.id IS NOT NULL);
                """, ("$session", id), ("$position", position), ("$question", q.Id), ("$key", q.Key), ("$prompt", q.Prompt),
                ("$options", JsonSerializer.Serialize(q.Options)), ("$correct", q.CorrectIndex), ("$explanation", q.Explanation),
                ("$file", q.Filename), ("$page", q.Page), ("$excerpt", q.Excerpt), ("$subject_scope", subjectScope),
                ("$topic_scope", topicScope), ("$subject_label", q.SubjectLabel), ("$topic_label", q.TopicLabel));
            if (answer.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("A question is no longer available. Refresh the question bank.");
        }
        transaction.Commit();
        return Read(id)!;
    }

    public void SelectAnswer(long id, int position, int? selected, long elapsedMilliseconds)
    {
        if (selected is < 0 or > 3)
            throw new ArgumentOutOfRangeException(nameof(selected));
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var update = Sql(connection, transaction, """
            UPDATE practice_answers SET selected_index = $selected
            WHERE session_id = $id AND position = $position
                AND EXISTS (SELECT 1 FROM practice_sessions WHERE id = $id AND state = 'draft');
            """, ("$id", id), ("$position", position), ("$selected", selected));
        if (update.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("This practice question can no longer be changed.");
        Checkpoint(connection, transaction, id, elapsedMilliseconds);
        transaction.Commit();
    }

    public void Checkpoint(long id, long elapsedMilliseconds)
    {
        using var connection = database.OpenConnection();
        Checkpoint(connection, null, id, elapsedMilliseconds);
    }

    public ScoredAttempt Finish(long id, DateTimeOffset finished, long elapsedMilliseconds)
    {
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var update = Sql(connection, transaction, """
            UPDATE practice_sessions SET state = 'complete', finished_utc = $utc, elapsed_ms = MAX(elapsed_ms, $elapsed)
            WHERE id = $id AND state = 'draft';
            """, ("$id", id), ("$utc", finished.ToUniversalTime().ToString("O")), ("$elapsed", elapsedMilliseconds));
        update.ExecuteNonQuery();
        transaction.Commit();
        return Read(id) is { State: "complete" } attempt ? attempt
            : throw new InvalidOperationException("This attempt could not be finished.");
    }

    public void Abandon(long id)
    {
        using var connection = database.OpenConnection();
        using var command = Sql(connection, null, "UPDATE practice_sessions SET state = 'abandoned' WHERE id = $id AND state = 'draft';", ("$id", id));
        command.ExecuteNonQuery();
    }

    internal IReadOnlyDictionary<long, (long? SubjectId, long? TopicId, string Label)> Scopes()
    {
        using var connection = database.OpenConnection();
        using var query = Sql(connection, null, """
            SELECT p.id, p.subject_id, CASE WHEN m.removed_utc IS NULL THEN p.topic_id END,
                COALESCE(t.title, CASE WHEN p.kind = 'subject' THEN s.name END, p.label)
            FROM practice_scopes p LEFT JOIN subjects s ON s.id = p.subject_id
            LEFT JOIN study_topics t ON t.id = p.topic_id LEFT JOIN study_chapters c ON c.id = t.chapter_id
            LEFT JOIN materials m ON m.id = c.material_id;
            """);
        using var rows = query.ExecuteReader();
        var scopes = new Dictionary<long, (long?, long?, string)>();
        while (rows.Read())
            scopes.Add(rows.GetInt64(0), (Id(rows, 1), Id(rows, 2), rows.GetString(3)));
        return scopes;
    }

    internal IReadOnlySet<long> FlaggedQuestions()
    {
        using var connection = database.OpenConnection();
        using var query = Sql(connection, null, "SELECT id FROM questions WHERE flagged = 1;");
        using var rows = query.ExecuteReader();
        var flagged = new HashSet<long>();
        while (rows.Read())
            flagged.Add(rows.GetInt64(0));
        return flagged;
    }

    private IReadOnlyList<ScoredAttempt> ReadAttempts(string where, params (string, object?)[] parameters)
    {
        using var connection = database.OpenConnection();
        using var query = Sql(connection, null, $"""
            SELECT s.id, s.label, s.started_utc, s.finished_utc, s.state, s.elapsed_ms, {AnswerColumns}
            FROM practice_sessions s JOIN practice_answers a ON s.id = a.session_id
            WHERE {where} ORDER BY s.finished_utc DESC, s.id DESC, a.position;
            """, parameters);
        using var rows = query.ExecuteReader();
        var attempts = new List<ScoredAttempt>();
        var answers = new List<PracticeAnswer>();
        while (rows.Read())
        {
            var id = rows.GetInt64(0);
            if (attempts.Count == 0 || attempts[^1].Id != id)
            {
                answers = [];
                attempts.Add(new(id, rows.GetString(1), Parse(rows.GetString(2)), rows.IsDBNull(3) ? null : Parse(rows.GetString(3)),
                    rows.GetString(4), rows.GetInt64(5), answers));
            }
            answers.Add(new(rows.GetInt32(6), Id(rows, 7), rows.GetString(8), rows.GetString(9), DecodeOptions(rows.GetString(10)),
                rows.GetInt32(11), rows.IsDBNull(12) ? null : rows.GetInt32(12), rows.GetString(13), rows.GetString(14),
                rows.IsDBNull(15) ? null : rows.GetInt32(15), Text(rows, 16), Id(rows, 17), Id(rows, 18), rows.GetString(19), rows.GetString(20)));
        }
        return attempts;
    }

    private static DateTimeOffset Parse(string timestamp) => DateTimeOffset.Parse(timestamp, CultureInfo.InvariantCulture);

    private static void Checkpoint(SqliteConnection connection, SqliteTransaction? transaction, long id, long elapsed)
    {
        using var update = Sql(connection, transaction, """
            UPDATE practice_sessions SET elapsed_ms = MAX(elapsed_ms, $elapsed) WHERE id = $id AND state = 'draft';
            """, ("$id", id), ("$elapsed", elapsed));
        update.ExecuteNonQuery();
    }

    private static long? FindScope(SqliteConnection connection, SqliteTransaction transaction, long? subject, long? topic, string label)
    {
        if (!subject.HasValue)
            return null;
        var kind = topic.HasValue ? "topic" : "subject";
        using var insert = Sql(connection, transaction, """
            INSERT INTO practice_scopes(kind, subject_id, topic_id, label) VALUES ($kind, $subject, $topic, $label)
            ON CONFLICT DO NOTHING;
            """, ("$kind", kind), ("$subject", subject), ("$topic", topic), ("$label", label));
        insert.ExecuteNonQuery();
        using var select = Sql(connection, transaction, """
            SELECT id FROM practice_scopes WHERE kind = $kind AND subject_id = $subject AND topic_id IS $topic;
            """, ("$kind", kind), ("$subject", subject), ("$topic", topic));
        return (long?)select.ExecuteScalar();
    }
}
