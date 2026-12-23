using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Study;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.Data.Repositories;

public sealed partial class StudyRepository(StudyDatabase database)
{
    public IReadOnlyList<Subject> ListSubjects()
    {
        // Index older material before presenting counts. Existing outlines are skipped.
        EnsureSubjectOutlines(null);
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.id, s.name, s.remarks,
                (SELECT COUNT(*) FROM materials m WHERE m.subject_id = s.id AND m.removed_utc IS NULL),
                (SELECT COUNT(*) FROM study_chapters c LEFT JOIN materials m ON m.id = c.material_id
                 WHERE c.subject_id = s.id AND m.removed_utc IS NULL AND NOT EXISTS (
                    SELECT 1 FROM bundled_samples b WHERE b.subject_id = s.id AND b.material_id <> m.id AND m.sha256 = $legacy))
            FROM subjects s ORDER BY s.name COLLATE NOCASE, s.id;
            """;
        command.Parameters.AddWithValue("$legacy", BundledStudySample.LegacyDigest);
        using var reader = command.ExecuteReader();
        var subjects = new List<Subject>();
        while (reader.Read())
            subjects.Add(new(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetInt32(3), reader.GetInt32(4)));
        return subjects;
    }

    public long SaveSubject(long? id, string name, string? remarks)
    {
        name = name.Trim();
        if (name.Length is 0 or > 120)
            throw new ArgumentException("Enter a subject name of 1 to 120 characters.");
        if (remarks?.Length > 2000)
            throw new ArgumentException("Keep remarks to 2,000 characters or fewer.");

        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = id.HasValue
            ? "UPDATE subjects SET name = $name, remarks = $remarks WHERE id = $id RETURNING id;"
            : "INSERT INTO subjects(name, remarks, created_utc) VALUES ($name, $remarks, $utc) RETURNING id;";
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$remarks", remarks?.Trim() ?? "");
        if (id.HasValue)
            command.Parameters.AddWithValue("$id", id.Value);
        else
            command.Parameters.AddWithValue("$utc", UtcNow());
        return command.ExecuteScalar() is long savedId
            ? savedId
            : throw new InvalidOperationException("This subject is no longer available.");
    }

    public void DeleteSubject(long id)
    {
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM subjects WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<Material> ListMaterials(long subjectId, bool includeRemoved = false)
    {
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT m.id, m.name, m.kind, m.source_url,
                EXISTS (SELECT 1 FROM bundled_samples b WHERE b.subject_id = m.subject_id
                    AND b.material_id <> m.id AND m.sha256 = $legacy),
                m.removed_utc IS NOT NULL, m.copy_deleted_utc IS NOT NULL
            FROM materials m WHERE m.subject_id = $id AND ($includeRemoved OR m.removed_utc IS NULL)
            ORDER BY m.removed_utc IS NOT NULL, m.id;
            """;
        command.Parameters.AddWithValue("$id", subjectId);
        command.Parameters.AddWithValue("$includeRemoved", includeRemoved);
        command.Parameters.AddWithValue("$legacy", BundledStudySample.LegacyDigest);
        using var reader = command.ExecuteReader();
        var materials = new List<Material>();
        while (reader.Read())
            materials.Add(new(reader.GetInt64(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetBoolean(4), reader.GetBoolean(5), reader.GetBoolean(6)));
        return materials;
    }

    public IReadOnlyList<MaterialPage> ReadPages(long materialId)
    {
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT p.page_number, p.text FROM material_pages p JOIN materials m ON m.id = p.material_id
            WHERE p.material_id = $id AND m.removed_utc IS NULL ORDER BY p.position;
            """;
        command.Parameters.AddWithValue("$id", materialId);
        using var reader = command.ExecuteReader();
        var pages = new List<MaterialPage>();
        while (reader.Read())
            pages.Add(new(reader.IsDBNull(0) ? null : reader.GetInt32(0), reader.GetString(1)));
        return pages;
    }

    public ImportResult AddMaterial(long subjectId, ImportedMaterial material)
    {
        var outline = StudyOutlineParser.Parse(material.Pages);
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        var result = AddMaterial(connection, transaction, subjectId, material, outline);
        transaction.Commit();
        return result;
    }

    internal static ImportResult AddMaterial(SqliteConnection connection, SqliteTransaction transaction, long subjectId,
        ImportedMaterial material, OutlineDraft outline)
    {
        var hash = Convert.ToHexString(SHA256.HashData(material.ManagedCopy));
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT id FROM materials WHERE subject_id = $subject AND sha256 = $hash;";
        command.Parameters.AddWithValue("$subject", subjectId);
        command.Parameters.AddWithValue("$hash", hash);
        if (command.ExecuteScalar() is long existing)
            return new(existing, true);

        command.CommandText = """
            INSERT INTO materials(subject_id, name, kind, source_url, sha256, managed_copy, created_utc)
            VALUES ($subject, $name, $kind, $url, $hash, $copy, $utc) RETURNING id;
            """;
        command.Parameters.AddWithValue("$name", material.Name);
        command.Parameters.AddWithValue("$kind", material.Kind);
        command.Parameters.AddWithValue("$url", (object?)material.SourceUrl ?? DBNull.Value);
        command.Parameters.Add("$copy", SqliteType.Blob).Value = material.ManagedCopy;
        command.Parameters.AddWithValue("$utc", UtcNow());
        var id = (long)command.ExecuteScalar()!;
        using var pageInsert = MakeTextInsert(connection, transaction, id,
            "INSERT INTO material_pages(material_id, position, page_number, text) VALUES ($id, $position, $page, $text);");
        using var chunkInsert = MakeTextInsert(connection, transaction, id,
            "INSERT INTO document_chunks(material_id, position, page_number, text) VALUES ($id, $position, $page, $text);");
        var chunkPosition = 0;
        for (var i = 0; i < material.Pages.Count; i++)
        {
            var page = material.Pages[i];
            InsertText(pageInsert, i, page.PageNumber, page.Text);
            foreach (var chunk in SplitChunks(page.Text))
                InsertText(chunkInsert, chunkPosition++, page.PageNumber, chunk);
        }

        InsertOutline(connection, transaction, id, outline);
        return new(id, false);
    }

    public IReadOnlyList<SearchMatch> Search(long subjectId, string query)
    {
        var terms = SearchTerms().Matches(query).Take(12).Select(match => $"\"{match.Value}\"");
        var expression = string.Join(" OR ", terms);
        if (expression.Length == 0)
            return [];

        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT c.id, m.id, m.name, c.page_number, c.text
            FROM document_search
            JOIN document_chunks c ON c.id = document_search.rowid
            JOIN materials m ON m.id = c.material_id
            WHERE document_search MATCH $query AND m.subject_id = $subject AND m.removed_utc IS NULL
            ORDER BY rank, c.id LIMIT 5;
            """;
        command.Parameters.AddWithValue("$query", expression);
        command.Parameters.AddWithValue("$subject", subjectId);
        using var reader = command.ExecuteReader();
        var matches = new List<SearchMatch>();
        while (reader.Read())
            matches.Add(new(reader.GetInt64(0), reader.GetInt64(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3), reader.GetString(4)));
        return matches;
    }

    private static SqliteCommand MakeTextInsert(SqliteConnection connection, SqliteTransaction transaction, long id, string sql)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.Add("$position", SqliteType.Integer);
        command.Parameters.Add("$page", SqliteType.Integer);
        command.Parameters.Add("$text", SqliteType.Text);
        return command;
    }

    private static void InsertText(SqliteCommand command, int position, int? page, string text)
    {
        command.Parameters["$position"].Value = position;
        command.Parameters["$page"].Value = (object?)page ?? DBNull.Value;
        command.Parameters["$text"].Value = text;
        command.ExecuteNonQuery();
    }

    internal static IEnumerable<string> SplitChunks(string text)
    {
        // Four characters per token is an approximation for the initial local index.
        const int target = 1600;
        const int overlap = 200;
        var start = 0;
        while (start < text.Length)
        {
            var end = Math.Min(start + target, text.Length);
            if (end < text.Length)
            {
                while (end > start + target - overlap && !char.IsWhiteSpace(text[end]))
                    end--;
                if (char.IsLowSurrogate(text[end]))
                    end--;
            }

            yield return text[start..end].Trim();
            if (end == text.Length)
                yield break;
            start = end - overlap;
            if (char.IsLowSurrogate(text[start]))
                start--;
        }
    }

    private static string UtcNow() => DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"[\p{L}\p{N}]{1,64}", RegexOptions.NonBacktracking)]
    private static partial Regex SearchTerms();
}
