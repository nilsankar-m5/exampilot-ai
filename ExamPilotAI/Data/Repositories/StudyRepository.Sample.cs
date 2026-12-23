using System.Security.Cryptography;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Study;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.Data.Repositories;

public sealed partial class StudyRepository
{
    internal SampleStudy? FindBundledSample(string key, int minimumVersion)
    {
        using var connection = database.OpenConnection();
        var sample = ReadBundle(connection, null, key);
        return sample is { } found && found.Version >= minimumVersion ? found.Sample : null;
    }

    internal SampleStudy InstallBundledSample(string key, int version, ImportedMaterial material)
    {
        var outline = StudyOutlineParser.Parse(material.Pages);
        using var connection = database.OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        var previous = ReadBundle(connection, transaction, key);
        if (previous is { } found && found.Version >= version)
            return found.Sample;

        var subjectId = previous?.Sample.SubjectId ?? FindLegacySample(connection, transaction, material);
        if (!subjectId.HasValue)
        {
            using var subject = Sql(connection, transaction, """
                INSERT INTO subjects(name, remarks, created_utc)
                VALUES ('Management Fundamentals', $remarks, $utc) RETURNING id;
                """, ("$remarks", BundledStudySample.LegacyRemarks), ("$utc", UtcNow()));
            subjectId = (long)subject.ExecuteScalar()!;
        }

        var result = AddMaterial(connection, transaction, subjectId.Value, material, outline);
        // Earlier Try Sample runs may already have imported these exact bytes.
        // Backfill that record from its stored page text, never from a newly extracted offset map.
        if (result.AlreadyExists)
        {
            using var pagesQuery = Sql(connection, transaction, """
                SELECT page_number, text FROM material_pages WHERE material_id = $id ORDER BY position;
                """, ("$id", result.MaterialId));
            var pages = new List<MaterialPage>();
            using (var rows = pagesQuery.ExecuteReader())
                while (rows.Read())
                    pages.Add(new(rows.IsDBNull(0) ? null : rows.GetInt32(0), rows.GetString(1)));
            InsertOutline(connection, transaction, result.MaterialId, StudyOutlineParser.Parse(pages));
        }
        using var install = Sql(connection, transaction, """
            INSERT INTO bundled_samples(sample_key, bundle_version, subject_id, material_id)
            VALUES ($key, $version, $subject, $material)
            ON CONFLICT(sample_key) DO UPDATE SET bundle_version = excluded.bundle_version, material_id = excluded.material_id;
            """, ("$key", key), ("$version", version), ("$subject", subjectId.Value), ("$material", result.MaterialId));
        install.ExecuteNonQuery();
        transaction.Commit();
        return new(subjectId.Value, result.MaterialId);
    }

    private static long? FindLegacySample(SqliteConnection connection, SqliteTransaction transaction, ImportedMaterial replacement)
    {
        var digest = Convert.ToHexString(SHA256.HashData(replacement.ManagedCopy));
        using var candidates = Sql(connection, transaction, """
            SELECT DISTINCT s.id FROM subjects s JOIN materials m ON m.subject_id = s.id
            WHERE s.name = $name AND s.remarks = $remarks AND m.name = $file AND m.kind = 'PDF'
              AND m.sha256 IN ($legacy, $current)
              AND NOT EXISTS (SELECT 1 FROM bundled_samples b WHERE b.subject_id = s.id)
            LIMIT 2;
            """, ("$name", BundledStudySample.LegacyName), ("$remarks", BundledStudySample.LegacyRemarks),
            ("$file", DocumentImporter.SampleName), ("$legacy", BundledStudySample.LegacyDigest), ("$current", digest));
        using var rows = candidates.ExecuteReader();
        if (!rows.Read())
            return null;
        var id = rows.GetInt64(0);
        return rows.Read() ? null : id;
    }

    private static (int Version, SampleStudy Sample)? ReadBundle(
        SqliteConnection connection, SqliteTransaction? transaction, string key)
    {
        using var command = Sql(connection, transaction, """
            SELECT bundle_version, subject_id, material_id FROM bundled_samples WHERE sample_key = $key;
            """, ("$key", key));
        using var rows = command.ExecuteReader();
        return rows.Read() ? (rows.GetInt32(0), new SampleStudy(rows.GetInt64(1), rows.GetInt64(2))) : null;
    }
}
