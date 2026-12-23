namespace ExamPilotAI.Data.Migrations;

internal static class AddStructuredStudy
{
    internal const string Sql = """
        ALTER TABLE materials ADD COLUMN removed_utc TEXT;
        ALTER TABLE materials ADD COLUMN copy_deleted_utc TEXT;
        ALTER TABLE generation_sources ADD COLUMN excerpt TEXT;

        UPDATE generation_sources SET excerpt = (
            SELECT c.text FROM document_chunks c
            WHERE c.material_id = generation_sources.material_id AND 's' || c.id = generation_sources.source_key
        ) WHERE material_id IS NOT NULL;

        CREATE TABLE study_outlines (
            material_id INTEGER PRIMARY KEY REFERENCES materials(id) ON DELETE CASCADE,
            is_fallback INTEGER NOT NULL CHECK (is_fallback IN (0, 1)),
            manually_edited INTEGER NOT NULL DEFAULT 0 CHECK (manually_edited IN (0, 1))
        );
        CREATE TABLE study_chapters (
            id INTEGER PRIMARY KEY,
            material_id INTEGER NOT NULL REFERENCES study_outlines(material_id) ON DELETE CASCADE,
            position INTEGER NOT NULL CHECK (position >= 0),
            title TEXT NOT NULL,
            kind TEXT NOT NULL CHECK (kind IN ('Chapter', 'Unit')),
            UNIQUE (material_id, position), UNIQUE (id, material_id)
        );
        CREATE TABLE study_topics (
            id INTEGER PRIMARY KEY, chapter_id INTEGER NOT NULL,
            material_id INTEGER NOT NULL, position INTEGER NOT NULL CHECK (position >= 0), title TEXT NOT NULL,
            FOREIGN KEY (chapter_id, material_id) REFERENCES study_chapters(id, material_id) ON DELETE CASCADE,
            UNIQUE (chapter_id, position), UNIQUE (id, material_id)
        );
        CREATE TABLE study_topic_spans (
            topic_id INTEGER NOT NULL, material_id INTEGER NOT NULL, position INTEGER NOT NULL CHECK (position >= 0),
            page_position INTEGER NOT NULL, start_offset INTEGER NOT NULL CHECK (start_offset >= 0),
            length INTEGER NOT NULL CHECK (length > 0),
            FOREIGN KEY (topic_id, material_id) REFERENCES study_topics(id, material_id) ON DELETE CASCADE,
            FOREIGN KEY (material_id, page_position) REFERENCES material_pages(material_id, position) ON DELETE CASCADE,
            PRIMARY KEY (topic_id, position)
        );
        CREATE TABLE study_topic_notes (
            topic_id INTEGER PRIMARY KEY REFERENCES study_topics(id) ON DELETE CASCADE,
            body TEXT NOT NULL, updated_utc TEXT NOT NULL
        );
        CREATE TABLE bundled_samples (
            sample_key TEXT PRIMARY KEY, bundle_version INTEGER NOT NULL,
            subject_id INTEGER NOT NULL REFERENCES subjects(id) ON DELETE CASCADE,
            material_id INTEGER NOT NULL REFERENCES materials(id) ON DELETE CASCADE
        );
        PRAGMA user_version = 4;
        """;
}
