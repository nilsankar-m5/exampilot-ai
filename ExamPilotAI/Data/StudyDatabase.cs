using System.IO;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.Data;

public sealed class StudyDatabase(string databasePath)
{
    private const int SchemaVersion = 9;

    public static string GetDefaultPath()
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (string.IsNullOrWhiteSpace(documents))
            throw new IOException("Windows could not resolve the Documents folder.");

        return Path.Combine(documents, "ExamPilot AI", "Data", "exampilot.db");
    }

    public SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true,
            Pooling = false
        }.ToString());

        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA journal_mode = WAL;";
        if (command.ExecuteScalar() is not string mode || !mode.Equals("wal", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("SQLite could not enable WAL mode.");

        using var transaction = connection.BeginTransaction(deferred: false);
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version;";
        var version = Convert.ToInt32(command.ExecuteScalar());
        if (version > SchemaVersion)
            throw new InvalidOperationException("This database requires a newer version of ExamPilot AI.");

        if (version == 0)
        {
            command.CommandText = """
                CREATE TABLE app_settings (
                    key TEXT NOT NULL PRIMARY KEY,
                    value TEXT NOT NULL
                );
                PRAGMA user_version = 1;
                """;
            command.ExecuteNonQuery();
        }

        if (version < 2)
        {
            command.CommandText = Migrations.AddStudyWorkspace.Sql;
            command.ExecuteNonQuery();
        }

        if (version < 3)
        {
            command.CommandText = Migrations.AddLearning.Sql;
            command.ExecuteNonQuery();
        }

        if (version < 4)
        {
            command.CommandText = Migrations.AddStructuredStudy.Sql;
            command.ExecuteNonQuery();
        }

        if (version < 5)
        {
            command.CommandText = Migrations.AddSubjectChapters.Sql;
            command.ExecuteNonQuery();
        }

        if (version < 6)
        {
            command.CommandText = Migrations.AddOfflinePractice.Sql;
            command.ExecuteNonQuery();
        }

        if (version < 7)
            Migrations.AddPracticeSourceMaterial.Apply(command);

        if (version < 8)
        {
            command.CommandText = Migrations.AddPracticeDismissals.Sql;
            command.ExecuteNonQuery();
        }

        if (version < 9)
        {
            command.CommandText = Migrations.AddScoredPractice.Sql;
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }
}
