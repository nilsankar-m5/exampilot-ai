namespace ExamPilotAI.Data.Migrations;

internal static class AddStudyWorkspace
{
    internal const string Sql = """
        CREATE TABLE subjects (
            id INTEGER PRIMARY KEY,
            name TEXT NOT NULL CHECK (length(trim(name)) > 0),
            remarks TEXT NOT NULL,
            created_utc TEXT NOT NULL
        );
        CREATE TABLE materials (
            id INTEGER PRIMARY KEY,
            subject_id INTEGER NOT NULL REFERENCES subjects(id) ON DELETE CASCADE,
            name TEXT NOT NULL,
            kind TEXT NOT NULL,
            source_url TEXT,
            sha256 TEXT NOT NULL,
            managed_copy BLOB NOT NULL,
            created_utc TEXT NOT NULL,
            UNIQUE (subject_id, sha256)
        );
        CREATE TABLE material_pages (
            material_id INTEGER NOT NULL REFERENCES materials(id) ON DELETE CASCADE,
            position INTEGER NOT NULL,
            page_number INTEGER,
            text TEXT NOT NULL,
            PRIMARY KEY (material_id, position)
        );
        CREATE TABLE document_chunks (
            id INTEGER PRIMARY KEY,
            material_id INTEGER NOT NULL REFERENCES materials(id) ON DELETE CASCADE,
            position INTEGER NOT NULL,
            page_number INTEGER,
            text TEXT NOT NULL,
            UNIQUE (material_id, position)
        );
        CREATE VIRTUAL TABLE document_search USING fts5(
            text, content='document_chunks', content_rowid='id', tokenize='unicode61'
        );
        CREATE TRIGGER document_chunks_insert AFTER INSERT ON document_chunks BEGIN
            INSERT INTO document_search(rowid, text) VALUES (new.id, new.text);
        END;
        CREATE TRIGGER document_chunks_delete AFTER DELETE ON document_chunks BEGIN
            INSERT INTO document_search(document_search, rowid, text) VALUES ('delete', old.id, old.text);
        END;
        PRAGMA user_version = 2;
        """;
}
