using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using ExamPilotAI.Models;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.Data.Repositories;

public sealed partial class LearningRepository(StudyDatabase database)
{
    public IReadOnlyList<LearningSession> Sessions() => Read(
        "SELECT id, title FROM chat_sessions ORDER BY id DESC;",
        row => new LearningSession(row.GetInt64(0), row.GetString(1)));

    public long CreateSession()
    {
        using var connection = database.OpenConnection();
        using var cmd = Command(connection, "INSERT INTO chat_sessions(title, created_utc) VALUES ('New conversation', $utc) RETURNING id;",
            null, ("$utc", UtcNow()));
        return (long)cmd.ExecuteScalar()!;
    }

    public IReadOnlyList<LearningAttachment> Attachments(long sessionId) => Read("""
        SELECT a.id, COALESCE(m.name, d.name), s.name
        FROM chat_attachments a LEFT JOIN materials m ON a.material_id = m.id
        LEFT JOIN subjects s ON s.id = m.subject_id LEFT JOIN learning_documents d ON a.document_id = d.id
        WHERE a.session_id = $session AND m.removed_utc IS NULL ORDER BY a.id;
        """, row => new LearningAttachment(row.GetInt64(0), row.GetString(1), TextOrNull(row, 2)), ("$session", sessionId));

    public IReadOnlyList<MaterialChoice> SubjectMaterials() => Read("""
        SELECT m.id, m.name, s.name FROM materials m JOIN subjects s ON s.id = m.subject_id
        WHERE m.removed_utc IS NULL
        ORDER BY s.name COLLATE NOCASE, m.name COLLATE NOCASE, m.id;
        """, row => new MaterialChoice(row.GetInt64(0), row.GetString(1), row.GetString(2)));

    public void AttachMaterials(long sessionId, IEnumerable<long> materialIds)
    {
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        foreach (var id in materialIds)
        {
            using var cmd = Command(connection, """
                INSERT INTO chat_attachments(session_id, material_id)
                SELECT $session, id FROM materials WHERE id = $id AND removed_utc IS NULL
                ON CONFLICT(session_id, material_id) DO NOTHING;
                """, transaction, ("$session", sessionId), ("$id", id));
            cmd.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public void AttachDocument(long sessionId, ImportedMaterial material)
    {
        var hash = Convert.ToHexString(SHA256.HashData(material.ManagedCopy));
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var add = Command(connection, """
            INSERT INTO learning_documents(name, sha256, managed_copy, created_utc)
            VALUES ($name, $sha, $copy, $utc) ON CONFLICT(sha256, name) DO NOTHING RETURNING id;
            """, transaction, ("$name", material.Name), ("$sha", hash), ("$copy", material.ManagedCopy), ("$utc", UtcNow()));
        var result = add.ExecuteScalar();
        long id;
        if (result is long inserted)
        {
            id = inserted;
            var position = 0;
            foreach (var page in material.Pages)
            foreach (var chunk in StudyRepository.SplitChunks(page.Text))
            {
                using var write = Command(connection, """
                    INSERT INTO learning_document_chunks(document_id, position, page_number, text)
                    VALUES ($id, $position, $page, $text);
                    """, transaction, ("$id", id), ("$position", position++), ("$page", page.PageNumber), ("$text", chunk));
                write.ExecuteNonQuery();
            }
        }
        else
        {
            using var existing = Command(connection,
                "SELECT id FROM learning_documents WHERE sha256 = $sha AND name = $name;",
                transaction, ("$sha", hash), ("$name", material.Name));
            id = (long)existing.ExecuteScalar()!;
        }

        using var link = Command(connection, """
            INSERT INTO chat_attachments(session_id, document_id) VALUES ($session, $id)
            ON CONFLICT(session_id, document_id) DO NOTHING;
            """, transaction, ("$session", sessionId), ("$id", id));
        link.ExecuteNonQuery();
        transaction.Commit();
    }

    public void Detach(long sessionId, long attachmentId) =>
        Execute("DELETE FROM chat_attachments WHERE session_id = $session AND id = $id;",
            ("$session", sessionId), ("$id", attachmentId));

    public IReadOnlyList<LearningPassage> Retrieve(long sessionId, string query, bool representative)
    {
        if (representative)
        {
            return Read("""
                WITH attached AS (
                    SELECT 's' || c.id AS key, m.name, c.page_number, c.text,
                        m.subject_id, m.id AS material_id, NULL AS document_id, a.id AS attachment, c.position
                    FROM chat_attachments a JOIN materials m ON m.id = a.material_id
                    JOIN document_chunks c ON c.material_id = m.id WHERE a.session_id = $session AND m.removed_utc IS NULL
                    UNION ALL
                    SELECT 'a' || c.id, d.name, c.page_number, c.text,
                        NULL, NULL, d.id, a.id, c.position
                    FROM chat_attachments a JOIN learning_documents d ON d.id = a.document_id
                    JOIN learning_document_chunks c ON c.document_id = d.id WHERE a.session_id = $session
                ), sized AS (
                    SELECT *, MAX(position) OVER (PARTITION BY attachment) AS last FROM attached
                ), ranked AS (
                    SELECT *, ROW_NUMBER() OVER (PARTITION BY attachment ORDER BY CASE
                        WHEN position = 0 THEN 0 WHEN position = last / 2 THEN 1
                        WHEN position = last THEN 2 ELSE 3 END, position) AS turn FROM sized
                )
                SELECT key, name, page_number, text, subject_id, material_id, document_id
                FROM ranked ORDER BY turn, attachment LIMIT 5;
                """, Passage, ("$session", sessionId));
        }

        var terms = Terms().Matches(query).Select(match => match.Value)
            .Where(term => term.Length > 1).Distinct(StringComparer.OrdinalIgnoreCase).Take(12).Select(term => $"\"{term}\"");
        var expression = string.Join(" OR ", terms);
        if (expression.Length == 0)
            return [];
        return Read("""
            SELECT 's' || c.id AS key, m.name, c.page_number, c.text, m.subject_id, m.id,
                   NULL AS document_id, document_search.rank AS score
            FROM document_search JOIN document_chunks c ON c.id = document_search.rowid
            JOIN materials m ON m.id = c.material_id JOIN chat_attachments a ON a.material_id = m.id
            WHERE document_search MATCH $query AND a.session_id = $session AND m.removed_utc IS NULL
            UNION ALL
            SELECT 'a' || c.id, d.name, c.page_number, c.text, NULL, NULL, d.id, learning_document_search.rank
            FROM learning_document_search JOIN learning_document_chunks c ON c.id = learning_document_search.rowid
            JOIN learning_documents d ON d.id = c.document_id JOIN chat_attachments a ON a.document_id = d.id
            WHERE learning_document_search MATCH $query AND a.session_id = $session
            ORDER BY score, key LIMIT 5;
            """, Passage, ("$session", sessionId), ("$query", expression));
    }

    public IReadOnlyList<LearningMessage> Messages(long sessionId) => Read("""
        SELECT m.id, m.role, m.body, CASE WHEN m.state = 'streaming' THEN 'partial' ELSE m.state END, g.kind
        FROM chat_messages m LEFT JOIN learning_generations g ON m.generation_id = g.id
        WHERE m.session_id = $session ORDER BY m.id;
        """, row => new LearningMessage(row.GetInt64(0), row.GetString(1), row.GetString(2), row.GetString(3), TextOrNull(row, 4)),
        ("$session", sessionId));

    public IReadOnlyList<(string Role, string Text)> RecentMessages(long sessionId) => Read("""
        SELECT m.role, substr(m.body, 1, 900) FROM chat_messages m
        JOIN learning_generations g ON g.id = m.generation_id
        WHERE m.session_id = $session AND g.kind <> 'Mcq' AND m.state = 'complete'
          AND EXISTS (SELECT 1 FROM chat_messages a WHERE a.generation_id = g.id AND a.role = 'assistant' AND a.state = 'complete')
          AND NOT EXISTS (SELECT 1 FROM generation_sources src JOIN materials m ON m.id = src.material_id
                          WHERE src.generation_id = g.id AND m.removed_utc IS NOT NULL)
        ORDER BY m.id DESC LIMIT 8;
        """, row => (row.GetString(0), row.GetString(1)), ("$session", sessionId)).Reverse().ToArray();

    public bool HasRemovedSource(long sessionId, long messageId) => Read("""
        SELECT 1 FROM chat_messages message
        JOIN generation_sources src ON src.generation_id = message.generation_id
        JOIN materials m ON m.id = src.material_id
        WHERE message.session_id = $session AND message.id = $id AND m.removed_utc IS NOT NULL
        LIMIT 1;
        """, row => row.GetInt32(0), ("$session", sessionId), ("$id", messageId)).Count > 0;

    public LearningTurn BeginTurn(long sessionId, LearningAction action, string userText, IReadOnlyList<LearningPassage> sources)
    {
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        var now = UtcNow();
        using var generation = Command(connection, """
            INSERT INTO learning_generations(session_id, kind, created_utc) VALUES ($session, $kind, $utc) RETURNING id;
            """, transaction, ("$session", sessionId), ("$kind", action.ToString()), ("$utc", now));
        var generationId = (long)generation.ExecuteScalar()!;
        foreach (var source in sources)
        {
            using var sourceInsert = Command(connection, """
                INSERT INTO generation_sources(generation_id, source_key, name, page_number, subject_id, material_id, document_id, excerpt)
                VALUES ($gen, $key, $name, $page, (SELECT id FROM subjects WHERE id = $subject),
                    (SELECT id FROM materials WHERE id = $material), (SELECT id FROM learning_documents WHERE id = $document), $excerpt);
                """, transaction, ("$gen", generationId), ("$key", source.Key), ("$name", source.Name), ("$page", source.Page),
                ("$subject", source.SubjectId), ("$material", source.MaterialId), ("$document", source.DocumentId),
                ("$excerpt", source.Text));
            sourceInsert.ExecuteNonQuery();
        }

        using var title = Command(connection, """
            UPDATE chat_sessions SET title = $title
            WHERE id = $session AND NOT EXISTS (SELECT 1 FROM chat_messages WHERE session_id = $session);
            """, transaction, ("$session", sessionId), ("$title", Title(userText)));
        title.ExecuteNonQuery();
        using var messages = Command(connection, """
            INSERT INTO chat_messages(session_id, generation_id, role, body, state, created_utc)
            VALUES ($session, $gen, 'user', $text, 'complete', $utc),
                   ($session, $gen, 'assistant', '', 'streaming', $utc) RETURNING id;
            """, transaction, ("$session", sessionId), ("$gen", generationId), ("$text", userText), ("$utc", now));
        long messageId;
        using (var rows = messages.ExecuteReader())
        {
            rows.Read();
            rows.Read();
            messageId = rows.GetInt64(0);
        }
        transaction.Commit();
        return new(generationId, messageId);
    }

    public void SaveProgress(LearningTurn turn, string body, string state) =>
        Execute("UPDATE chat_messages SET body = $body, state = $state WHERE id = $id AND state = 'streaming';",
            ("$body", body), ("$state", state), ("$id", turn.MessageId));

    public void CompleteSummary(LearningTurn turn, string body, string citations)
    {
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var save = Command(connection, """
            INSERT INTO summaries(generation_id, body, citations, created_utc) VALUES ($gen, $body, $cite, $utc);
            """, transaction, ("$gen", turn.GenerationId), ("$body", body), ("$cite", citations), ("$utc", UtcNow()));
        save.ExecuteNonQuery();
        Complete(connection, transaction, turn, body);
        transaction.Commit();
    }

    public void CompleteQuestions(LearningTurn turn, IReadOnlyList<GeneratedQuestion> questions, QuestionDifficulty difficulty)
    {
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var set = Command(connection, """
            INSERT INTO question_sets(generation_id, difficulty, created_utc) VALUES ($gen, $difficulty, $utc) RETURNING id;
            """, transaction, ("$gen", turn.GenerationId), ("$difficulty", difficulty.ToString()), ("$utc", UtcNow()));
        var id = (long)set.ExecuteScalar()!;
        foreach (var question in questions)
        {
            using var insert = Command(connection, """
                INSERT INTO questions(set_id, question, normalized_question, options, correct_index, explanation, topic, difficulty, source_key)
                SELECT $set, $question, $identity, $options, $answer, $explanation, $topic, $difficulty, source_key
                FROM generation_sources WHERE generation_id = $gen AND source_key = $source;
                """, transaction, ("$set", id), ("$question", question.Question), ("$identity", question.Identity),
                ("$options", JsonSerializer.Serialize(question.Options)), ("$answer", question.CorrectAnswerIndex),
                ("$explanation", question.Explanation), ("$topic", question.Topic), ("$difficulty", question.Difficulty.ToString()),
                ("$gen", turn.GenerationId), ("$source", question.SourceChunkId));
            if (insert.ExecuteNonQuery() != 1)
                throw new InvalidDataException("A question refers to a passage outside the selected context.");
        }
        Complete(connection, transaction, turn, $"Saved {questions.Count} questions. Open Saved Learning to review this set.");
        transaction.Commit();
    }

    public void ClearChat(long sessionId)
    {
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var cmd = Command(connection, """
            DELETE FROM chat_messages WHERE session_id = $session;
            DELETE FROM learning_generations WHERE session_id = $session
              AND id NOT IN (SELECT generation_id FROM summaries)
              AND id NOT IN (SELECT generation_id FROM question_sets);
            UPDATE chat_sessions SET title = 'New conversation' WHERE id = $session;
            """, transaction, ("$session", sessionId));
        cmd.ExecuteNonQuery();
        transaction.Commit();
    }

    public IReadOnlyList<SavedLearningItem> SavedItems() => Read("""
        SELECT x.id, x.kind, x.label, x.created_utc FROM (
            SELECT s.id, 'Summary' AS kind, 'Summary · ' || s.created_utc AS label, s.created_utc FROM summaries s
            UNION ALL
            SELECT s.id, 'Mcq', COUNT(q.id) || ' questions · ' || s.difficulty || ' · ' || s.created_utc, s.created_utc
            FROM question_sets s JOIN questions q ON q.set_id = s.id GROUP BY s.id
        ) x ORDER BY x.created_utc DESC;
        """, row => new SavedLearningItem(row.GetInt64(0), Enum.Parse<LearningAction>(row.GetString(1)), row.GetString(2)));

    public SavedSummary? ReadSummary(long id) => Read(
        "SELECT body, citations FROM summaries WHERE id = $id;",
        row => new SavedSummary(row.GetString(0), row.GetString(1)), ("$id", id)).SingleOrDefault();

    public IReadOnlyList<SavedQuestion> ReadQuestions(long id) => Read("""
        SELECT q.id, q.question, q.options, q.correct_index, q.explanation, q.topic, q.difficulty,
            src.name || CASE WHEN src.page_number IS NULL THEN '' ELSE ' · page ' || src.page_number END, q.flagged
        FROM questions q JOIN question_sets s ON s.id = q.set_id
        JOIN generation_sources src ON src.generation_id = s.generation_id AND src.source_key = q.source_key
        WHERE s.id = $id ORDER BY q.id;
        """, row => new SavedQuestion(row.GetInt64(0), row.GetString(1), JsonSerializer.Deserialize<string[]>(row.GetString(2))!,
        row.GetInt32(3), row.GetString(4), row.GetString(5), row.GetString(6), row.GetString(7), row.GetBoolean(8)), ("$id", id));

    public void FlagQuestion(long id, bool flagged) =>
        Execute("UPDATE questions SET flagged = $flagged WHERE id = $id;", ("$flagged", flagged), ("$id", id));

    private static void Complete(SqliteConnection connection, SqliteTransaction transaction, LearningTurn turn, string body)
    {
        using var cmd = Command(connection, "UPDATE chat_messages SET state = 'complete', body = $body WHERE id = $id;",
            transaction, ("$body", body), ("$id", turn.MessageId));
        cmd.ExecuteNonQuery();
    }

    private static LearningPassage Passage(SqliteDataReader row) => new(row.GetString(0), row.GetString(1),
        row.IsDBNull(2) ? null : row.GetInt32(2), row.GetString(3), IntOrNull(row, 4), IntOrNull(row, 5), IntOrNull(row, 6));

    private IReadOnlyList<T> Read<T>(string sql, Func<SqliteDataReader, T> map, params (string, object?)[] parameters)
    {
        using var connection = database.OpenConnection();
        using var cmd = Command(connection, sql, null, parameters);
        using var rows = cmd.ExecuteReader();
        var items = new List<T>();
        while (rows.Read())
            items.Add(map(rows));
        return items;
    }

    private void Execute(string sql, params (string, object?)[] parameters)
    {
        using var connection = database.OpenConnection();
        using var cmd = Command(connection, sql, null, parameters);
        cmd.ExecuteNonQuery();
    }

    private static SqliteCommand Command(SqliteConnection connection, string sql, SqliteTransaction? transaction,
        params (string Name, object? Value)[] parameters)
    {
        var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    private static string Title(string text)
    {
        var flat = text.ReplaceLineEndings(" ").Trim();
        if (flat.Length <= 60)
            return flat;
        var length = char.IsHighSurrogate(flat[59]) ? 59 : 60;
        return flat[..length].TrimEnd() + "…";
    }

    private static long? IntOrNull(SqliteDataReader row, int index) => row.IsDBNull(index) ? null : row.GetInt64(index);
    private static string? TextOrNull(SqliteDataReader row, int index) => row.IsDBNull(index) ? null : row.GetString(index);
    private static string UtcNow() => DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"[\p{L}\p{N}]{1,64}", RegexOptions.NonBacktracking)]
    private static partial Regex Terms();
}
