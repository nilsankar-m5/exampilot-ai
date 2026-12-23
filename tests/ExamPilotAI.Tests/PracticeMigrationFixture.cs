using System.IO;
using ExamPilotAI.Data;
using ExamPilotAI.Data.Migrations;

namespace ExamPilotAI.Tests;

internal static class PracticeMigrationFixture
{
    internal static StudyDatabase CreateVersionFiveLibrary(string folder)
    {
        var data = Directory.CreateDirectory(Path.Combine(folder, "Data"));
        var database = new StudyDatabase(Path.Combine(data.FullName, "exampilot.db"));
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE app_settings (key TEXT NOT NULL PRIMARY KEY, value TEXT NOT NULL);"
            + AddStudyWorkspace.Sql + AddLearning.Sql + AddStructuredStudy.Sql + AddSubjectChapters.Sql;
        command.ExecuteNonQuery();
        return database;
    }

    internal static void ApplyEarlyVersionSix(StudyDatabase database)
    {
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        // The first M4-R3 build created this table before linking practice items to materials.
        command.CommandText = """
            CREATE TABLE offline_practice_items (
                id INTEGER PRIMARY KEY,
                subject_id INTEGER NOT NULL REFERENCES subjects(id) ON DELETE CASCADE,
                chapter_id INTEGER REFERENCES study_chapters(id) ON DELETE SET NULL,
                topic_id INTEGER REFERENCES study_topics(id) ON DELETE SET NULL,
                mode INTEGER NOT NULL CHECK (mode BETWEEN 0 AND 2),
                prompt TEXT NOT NULL,
                prompt_key TEXT NOT NULL,
                answer TEXT NOT NULL,
                reviewed INTEGER NOT NULL CHECK (reviewed IN (0, 1)),
                generation_key TEXT,
                filename TEXT NOT NULL,
                page INTEGER,
                excerpt TEXT NOT NULL,
                created_utc TEXT NOT NULL
            );
            CREATE INDEX offline_practice_scope ON offline_practice_items(subject_id, chapter_id, mode, topic_id);
            CREATE UNIQUE INDEX offline_practice_prompt ON offline_practice_items(subject_id, chapter_id, topic_id, mode, prompt_key)
                WHERE chapter_id IS NOT NULL AND topic_id IS NOT NULL;
            CREATE UNIQUE INDEX offline_practice_origin ON offline_practice_items(subject_id, chapter_id, topic_id, mode, generation_key)
                WHERE generation_key IS NOT NULL AND chapter_id IS NOT NULL AND topic_id IS NOT NULL;
            PRAGMA user_version = 6;
            """;
        command.ExecuteNonQuery();
    }
}
