namespace ExamPilotAI.Data.Migrations;

internal static class AddSubjectChapters
{
    internal const string Sql = """
        CREATE TABLE study_chapters_next (
            id INTEGER PRIMARY KEY,
            subject_id INTEGER NOT NULL REFERENCES subjects(id) ON DELETE CASCADE,
            material_id INTEGER REFERENCES study_outlines(material_id) ON DELETE CASCADE,
            position INTEGER NOT NULL CHECK (position >= 0),
            title TEXT NOT NULL,
            kind TEXT NOT NULL CHECK (kind IN ('Chapter', 'Unit')),
            UNIQUE (material_id, position)
        );
        CREATE TABLE study_topics_next (
            id INTEGER PRIMARY KEY, chapter_id INTEGER NOT NULL REFERENCES study_chapters_next(id) ON DELETE CASCADE,
            position INTEGER NOT NULL CHECK (position >= 0), title TEXT NOT NULL,
            UNIQUE (chapter_id, position)
        );
        CREATE TABLE study_topic_spans_next (
            topic_id INTEGER NOT NULL REFERENCES study_topics_next(id) ON DELETE CASCADE,
            material_id INTEGER NOT NULL, position INTEGER NOT NULL CHECK (position >= 0),
            page_position INTEGER NOT NULL, start_offset INTEGER NOT NULL CHECK (start_offset >= 0),
            length INTEGER NOT NULL CHECK (length > 0),
            FOREIGN KEY (material_id, page_position) REFERENCES material_pages(material_id, position) ON DELETE CASCADE,
            PRIMARY KEY (topic_id, position)
        );
        CREATE TABLE study_topic_notes_next (
            topic_id INTEGER PRIMARY KEY REFERENCES study_topics_next(id) ON DELETE CASCADE,
            body TEXT NOT NULL, updated_utc TEXT NOT NULL
        );
        INSERT INTO study_chapters_next SELECT c.id, m.subject_id, c.material_id, c.position, c.title, c.kind
            FROM study_chapters c JOIN materials m ON m.id = c.material_id;
        INSERT INTO study_topics_next SELECT id, chapter_id, position, title FROM study_topics;
        INSERT INTO study_topic_spans_next SELECT * FROM study_topic_spans;
        INSERT INTO study_topic_notes_next SELECT * FROM study_topic_notes;
        DROP TABLE study_topic_notes;
        DROP TABLE study_topic_spans;
        DROP TABLE study_topics;
        DROP TABLE study_chapters;
        ALTER TABLE study_chapters_next RENAME TO study_chapters;
        ALTER TABLE study_topics_next RENAME TO study_topics;
        ALTER TABLE study_topic_spans_next RENAME TO study_topic_spans;
        ALTER TABLE study_topic_notes_next RENAME TO study_topic_notes;
        CREATE INDEX study_chapters_subject ON study_chapters(subject_id, material_id, position);
        PRAGMA user_version = 5;
        """;
}
