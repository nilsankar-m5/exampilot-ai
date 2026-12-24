using System.IO;
using System.Text;
using ExamPilotAI.Data;
using ExamPilotAI.Data.Repositories;

namespace ExamPilotAI.Services.Settings;

public sealed class StudyStorage : IDisposable
{
    private readonly FileStream lease;
    private readonly string locationFile;
    public string Folder { get; private set; }
    public StudyRepository Repository { get; private set; }
    public LearningRepository Learning => new(new StudyDatabase(DatabasePath(Folder)));
    public OfflinePracticeRepository Practice => new(new StudyDatabase(DatabasePath(Folder)), Repository);
    public QuestionBankRepository QuestionBank => new(new StudyDatabase(DatabasePath(Folder)));
    public PracticeRepository ScoredPractice => new(new StudyDatabase(DatabasePath(Folder)));

    private StudyStorage(string folder, string locationFile, FileStream lease)
    {
        Folder = folder;
        this.locationFile = locationFile;
        this.lease = lease;
        var database = new StudyDatabase(CreateLayout(folder));
        database.Initialize();
        Repository = new(database);
    }

    public static StudyStorage Open()
    {
        var settings = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(settings))
            throw new IOException("Windows could not resolve the local settings folder.");
        return Open(Path.GetDirectoryName(Path.GetDirectoryName(StudyDatabase.GetDefaultPath()))!,
            Path.Combine(settings, "ExamPilot AI"));
    }

    public static StudyStorage Open(string defaultFolder, string settingsFolder)
    {
        Directory.CreateDirectory(settingsFolder);
        FileStream lease;
        try
        {
            lease = new FileStream(Path.Combine(settingsFolder, "study-storage.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException ex)
        {
            throw new IOException("Close other ExamPilot AI windows before opening the study library.", ex);
        }

        try
        {
            var locationFile = Path.Combine(settingsFolder, "study-location.txt");
            var configured = File.Exists(locationFile);
            var folder = Path.GetFullPath(configured ? File.ReadAllText(locationFile).Trim() : defaultFolder);
            if (configured && !File.Exists(DatabasePath(folder)))
                throw new IOException("The configured study database is unavailable. Reconnect its drive and try again.");
            return new(folder, locationFile, lease);
        }
        catch
        {
            lease.Dispose();
            throw;
        }
    }

    public void ResetConfirmed()
    {
        using var connection = new StudyDatabase(DatabasePath(Folder)).OpenConnection();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        // Suspend only completion retention during this transaction. Restore the original definitions before committing.
        command.CommandText = """
            SELECT sql FROM sqlite_schema WHERE type='trigger'
            AND name IN ('practice_complete_retained','practice_answer_delete_draft_only');
            """;
        var guards = new List<string>();
        using (var reader = command.ExecuteReader())
            while (reader.Read()) guards.Add(reader.GetString(0));
        if (guards.Count != 2) throw new InvalidOperationException("Practice safeguards are missing.");
        command.CommandText = """
            DROP TRIGGER practice_complete_retained;
            DROP TRIGGER practice_answer_delete_draft_only;
            DELETE FROM practice_answers;
            DELETE FROM practice_sessions;
            DELETE FROM practice_scopes;
            DELETE FROM bookmarks;
            DELETE FROM questions;
            DELETE FROM question_sets;
            DELETE FROM summaries;
            DELETE FROM chat_messages;
            DELETE FROM generation_sources;
            DELETE FROM learning_generations;
            DELETE FROM chat_attachments;
            DELETE FROM chat_sessions;
            DELETE FROM learning_document_chunks;
            DELETE FROM learning_documents;
            DELETE FROM offline_practice_dismissals;
            DELETE FROM offline_practice_items;
            DELETE FROM document_chunks;
            DELETE FROM subjects;
            """;
        command.ExecuteNonQuery();
        foreach (var guard in guards)
        {
            command.CommandText = guard;
            command.ExecuteNonQuery();
        }
        command.CommandText = "PRAGMA foreign_key_check";
        using (var violations = command.ExecuteReader())
            if (violations.Read()) throw new InvalidOperationException("Reset integrity check failed.");
        transaction.Commit();
    }

    public void MigrateTo(string destination)
    {
        var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        if (string.Equals(folder, Path.TrimEndingDirectorySeparator(Folder), StringComparison.OrdinalIgnoreCase))
            return;
        if (folder.StartsWith(@"\\", StringComparison.Ordinal) ||
            new DriveInfo(Path.GetPathRoot(folder)!).DriveType == DriveType.Network)
            throw new IOException("Choose a folder on a local drive for the SQLite study database.");

        var target = DatabasePath(folder);
        if (File.Exists(target) || File.Exists(target + "-wal") || File.Exists(target + "-shm"))
            throw new IOException("That folder already contains an ExamPilot AI database. Choose an unused folder.");

        CreateLayout(folder);
        var temporary = Path.Combine(Path.GetDirectoryName(target)!, $".migration-{Guid.NewGuid():N}.db");
        var settingsTemp = locationFile + "." + Guid.NewGuid().ToString("N");
        try
        {
            var candidate = new StudyDatabase(temporary);
            using (var source = new StudyDatabase(DatabasePath(Folder)).OpenConnection())
            using (var copy = candidate.OpenConnection())
            {
                source.BackupDatabase(copy);
                using var check = copy.CreateCommand();
                check.CommandText = "PRAGMA integrity_check;";
                if (!string.Equals(check.ExecuteScalar() as string, "ok", StringComparison.Ordinal))
                    throw new IOException("The copied database failed verification. The current library is still active.");
                check.CommandText = "PRAGMA foreign_key_check;";
                if (check.ExecuteScalar() is not null)
                    throw new IOException("The copied database contains invalid relationships. The current library is still active.");
            }

            // Closing both connections before publishing the copy releases SQLite's file handles and WAL.
            File.Move(temporary, target);
            using (var pointer = new FileStream(settingsTemp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                pointer.Write(Encoding.UTF8.GetBytes(folder));
                pointer.Flush(flushToDisk: true);
            }
            File.Move(settingsTemp, locationFile, overwrite: true);
            Folder = folder;
            Repository = new(new StudyDatabase(target));
        }
        finally
        {
            foreach (var path in new[] { temporary, temporary + "-wal", temporary + "-shm", settingsTemp })
            {
                try { File.Delete(path); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private static string CreateLayout(string folder)
    {
        foreach (var name in new[] { "Data", "Materials", "Exports", "Backups" })
            Directory.CreateDirectory(Path.Combine(folder, name));
        return DatabasePath(folder);
    }

    private static string DatabasePath(string folder) => Path.Combine(folder, "Data", "exampilot.db");

    public void Dispose() => lease.Dispose();
}
