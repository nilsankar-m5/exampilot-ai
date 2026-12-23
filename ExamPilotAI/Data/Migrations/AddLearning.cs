namespace ExamPilotAI.Data.Migrations;

internal static class AddLearning
{
    internal const string Sql = """
        CREATE TABLE chat_sessions (
            id INTEGER PRIMARY KEY, title TEXT NOT NULL, created_utc TEXT NOT NULL
        );
        CREATE TABLE learning_documents (
            id INTEGER PRIMARY KEY, name TEXT NOT NULL, sha256 TEXT NOT NULL,
            managed_copy BLOB NOT NULL, created_utc TEXT NOT NULL, UNIQUE (sha256, name)
        );
        CREATE TABLE learning_document_chunks (
            id INTEGER PRIMARY KEY, document_id INTEGER NOT NULL REFERENCES learning_documents(id) ON DELETE CASCADE,
            position INTEGER NOT NULL, page_number INTEGER, text TEXT NOT NULL, UNIQUE (document_id, position)
        );
        CREATE VIRTUAL TABLE learning_document_search USING fts5(
            text, content='learning_document_chunks', content_rowid='id', tokenize='unicode61'
        );
        CREATE TRIGGER learning_document_chunks_insert AFTER INSERT ON learning_document_chunks BEGIN
            INSERT INTO learning_document_search(rowid, text) VALUES (new.id, new.text);
        END;
        CREATE TRIGGER learning_document_chunks_delete AFTER DELETE ON learning_document_chunks BEGIN
            INSERT INTO learning_document_search(learning_document_search, rowid, text) VALUES ('delete', old.id, old.text);
        END;
        CREATE TABLE chat_attachments (
            id INTEGER PRIMARY KEY,
            session_id INTEGER NOT NULL REFERENCES chat_sessions(id) ON DELETE CASCADE,
            material_id INTEGER REFERENCES materials(id) ON DELETE CASCADE,
            document_id INTEGER REFERENCES learning_documents(id) ON DELETE CASCADE,
            CHECK ((material_id IS NULL) <> (document_id IS NULL)),
            UNIQUE (session_id, material_id), UNIQUE (session_id, document_id)
        );
        CREATE TABLE learning_generations (
            id INTEGER PRIMARY KEY, session_id INTEGER NOT NULL REFERENCES chat_sessions(id) ON DELETE CASCADE,
            kind TEXT NOT NULL, created_utc TEXT NOT NULL
        );
        CREATE INDEX learning_generations_session ON learning_generations(session_id);
        CREATE TABLE generation_sources (
            generation_id INTEGER NOT NULL REFERENCES learning_generations(id) ON DELETE CASCADE,
            source_key TEXT NOT NULL, name TEXT NOT NULL, page_number INTEGER,
            subject_id INTEGER REFERENCES subjects(id) ON DELETE SET NULL,
            material_id INTEGER REFERENCES materials(id) ON DELETE SET NULL,
            document_id INTEGER REFERENCES learning_documents(id) ON DELETE SET NULL,
            PRIMARY KEY (generation_id, source_key)
        );
        CREATE TABLE chat_messages (
            id INTEGER PRIMARY KEY, session_id INTEGER NOT NULL REFERENCES chat_sessions(id) ON DELETE CASCADE,
            generation_id INTEGER REFERENCES learning_generations(id) ON DELETE SET NULL,
            role TEXT NOT NULL CHECK (role IN ('user', 'assistant')),
            body TEXT NOT NULL, state TEXT NOT NULL CHECK (state IN ('complete', 'streaming', 'partial', 'failed')),
            created_utc TEXT NOT NULL
        );
        CREATE INDEX chat_messages_session ON chat_messages(session_id, id);
        CREATE TABLE summaries (
            id INTEGER PRIMARY KEY, generation_id INTEGER NOT NULL UNIQUE REFERENCES learning_generations(id) ON DELETE CASCADE,
            body TEXT NOT NULL, citations TEXT NOT NULL, created_utc TEXT NOT NULL
        );
        CREATE TABLE question_sets (
            id INTEGER PRIMARY KEY, generation_id INTEGER NOT NULL UNIQUE REFERENCES learning_generations(id) ON DELETE CASCADE,
            difficulty TEXT NOT NULL, created_utc TEXT NOT NULL
        );
        CREATE TABLE questions (
            id INTEGER PRIMARY KEY, set_id INTEGER NOT NULL REFERENCES question_sets(id) ON DELETE CASCADE,
            question TEXT NOT NULL, normalized_question TEXT NOT NULL UNIQUE, options TEXT NOT NULL,
            correct_index INTEGER NOT NULL CHECK (correct_index BETWEEN 0 AND 3),
            explanation TEXT NOT NULL, topic TEXT NOT NULL, difficulty TEXT NOT NULL,
            source_key TEXT NOT NULL, flagged INTEGER NOT NULL DEFAULT 0 CHECK (flagged IN (0, 1))
        );
        CREATE INDEX questions_set ON questions(set_id);
        PRAGMA user_version = 3;
        """;
}
