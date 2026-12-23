using System.IO;
using ExamPilotAI.Data;
using Xunit;

namespace ExamPilotAI.Tests;

public sealed class StudyDatabaseTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("ExamPilotAI-").FullName;

    private StudyDatabase Database => new(Path.Combine(directory, "Data", "exampilot.db"));

    [Fact]
    public void InitializeCreatesVersionedWalDatabaseWithForeignKeys()
    {
        Database.Initialize();

        using var connection = Database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";
        Assert.Equal(2L, command.ExecuteScalar());
        command.CommandText = "PRAGMA journal_mode;";
        Assert.Equal("wal", command.ExecuteScalar());
        command.CommandText = "PRAGMA foreign_keys;";
        Assert.Equal(1L, command.ExecuteScalar());
        command.CommandText = "SELECT count(*) FROM app_settings;";
        Assert.Equal(0L, command.ExecuteScalar());
    }

    [Fact]
    public void MigratingVersionOnePreservesStoredSettingsAndCanBeRepeated()
    {
        Directory.CreateDirectory(Path.Combine(directory, "Data"));
        using (var connection = Database.OpenConnection())
        {
            using var insert = connection.CreateCommand();
            insert.CommandText = """
                CREATE TABLE app_settings (key TEXT NOT NULL PRIMARY KEY, value TEXT NOT NULL);
                INSERT INTO app_settings (key, value) VALUES ($key, $value);
                PRAGMA user_version = 1;
                """;
            insert.Parameters.AddWithValue("$key", "sample");
            insert.Parameters.AddWithValue("$value", "saved");
            insert.ExecuteNonQuery();
        }

        Database.Initialize();
        Database.Initialize();

        using var reopened = Database.OpenConnection();
        using var select = reopened.CreateCommand();
        select.CommandText = "SELECT value FROM app_settings WHERE key = $key;";
        select.Parameters.AddWithValue("$key", "sample");
        Assert.Equal("saved", select.ExecuteScalar());
        select.CommandText = "SELECT count(*) FROM subjects;";
        Assert.Equal(0L, select.ExecuteScalar());
    }

    [Fact]
    public void InitializeRejectsNewerSchemaWithoutChangingItsVersion()
    {
        Database.Initialize();
        using var connection = Database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version = 3;";
        command.ExecuteNonQuery();

        Assert.Throws<InvalidOperationException>(() => Database.Initialize());
        command.CommandText = "PRAGMA user_version;";
        Assert.Equal(3L, command.ExecuteScalar());
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
