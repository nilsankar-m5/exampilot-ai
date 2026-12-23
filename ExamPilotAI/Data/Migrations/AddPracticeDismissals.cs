namespace ExamPilotAI.Data.Migrations;

internal static class AddPracticeDismissals
{
    internal const string Sql = """
        CREATE TABLE offline_practice_dismissals (
            subject_id INTEGER NOT NULL REFERENCES subjects(id) ON DELETE CASCADE,
            chapter_id INTEGER NOT NULL REFERENCES study_chapters(id) ON DELETE CASCADE,
            topic_id INTEGER NOT NULL REFERENCES study_topics(id) ON DELETE CASCADE,
            mode INTEGER NOT NULL,
            generation_key TEXT NOT NULL,
            PRIMARY KEY (subject_id, chapter_id, topic_id, mode, generation_key)
        );
        PRAGMA user_version = 8;
        """;
}
