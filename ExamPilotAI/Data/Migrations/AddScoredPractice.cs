namespace ExamPilotAI.Data.Migrations;

internal static class AddScoredPractice
{
    internal const string Sql = """
        CREATE TABLE practice_scopes (
            id INTEGER PRIMARY KEY,
            kind TEXT NOT NULL CHECK (kind IN ('subject', 'topic')),
            subject_id INTEGER REFERENCES subjects(id) ON DELETE SET NULL,
            topic_id INTEGER REFERENCES study_topics(id) ON DELETE SET NULL,
            label TEXT NOT NULL
        );
        CREATE UNIQUE INDEX practice_live_subject ON practice_scopes(subject_id) WHERE kind = 'subject' AND subject_id IS NOT NULL;
        CREATE UNIQUE INDEX practice_live_topic ON practice_scopes(topic_id) WHERE topic_id IS NOT NULL;
        CREATE TABLE practice_sessions (
            id INTEGER PRIMARY KEY,
            label TEXT NOT NULL,
            started_utc TEXT NOT NULL,
            finished_utc TEXT,
            state TEXT NOT NULL CHECK (state IN ('draft', 'complete', 'abandoned')),
            elapsed_ms INTEGER NOT NULL DEFAULT 0 CHECK (elapsed_ms >= 0),
            CHECK ((state = 'complete') = (finished_utc IS NOT NULL))
        );
        CREATE UNIQUE INDEX practice_single_draft ON practice_sessions(state) WHERE state = 'draft';
        CREATE INDEX practice_completed ON practice_sessions(state, finished_utc, id);
        CREATE TABLE practice_answers (
            session_id INTEGER NOT NULL REFERENCES practice_sessions(id) ON DELETE CASCADE,
            position INTEGER NOT NULL CHECK (position >= 0),
            question_id INTEGER REFERENCES questions(id) ON DELETE SET NULL,
            question_key TEXT NOT NULL,
            prompt TEXT NOT NULL,
            options TEXT NOT NULL,
            correct_index INTEGER NOT NULL CHECK (correct_index BETWEEN 0 AND 3),
            selected_index INTEGER CHECK (selected_index BETWEEN 0 AND 3),
            explanation TEXT NOT NULL,
            filename TEXT NOT NULL,
            page INTEGER,
            excerpt TEXT,
            subject_scope_id INTEGER REFERENCES practice_scopes(id),
            topic_scope_id INTEGER REFERENCES practice_scopes(id),
            subject_label TEXT NOT NULL,
            topic_label TEXT NOT NULL,
            PRIMARY KEY (session_id, position),
            UNIQUE (session_id, question_key)
        );
        CREATE INDEX practice_answers_subject ON practice_answers(subject_scope_id, session_id);
        CREATE INDEX practice_answers_topic ON practice_answers(topic_scope_id, session_id);
        CREATE INDEX practice_answers_question ON practice_answers(question_id);
        CREATE TABLE bookmarks (
            question_id INTEGER PRIMARY KEY REFERENCES questions(id) ON DELETE CASCADE,
            created_utc TEXT NOT NULL
        );
        CREATE TRIGGER practice_complete_immutable BEFORE UPDATE ON practice_sessions
        WHEN OLD.state = 'complete' BEGIN SELECT RAISE(ABORT, 'Completed practice is immutable'); END;
        CREATE TRIGGER practice_answer_draft_only BEFORE UPDATE OF session_id, position, question_key, prompt, options,
            correct_index, selected_index, explanation, filename, page, excerpt, subject_scope_id, topic_scope_id,
            subject_label, topic_label ON practice_answers
        WHEN (SELECT state FROM practice_sessions WHERE id = OLD.session_id) <> 'draft'
        BEGIN SELECT RAISE(ABORT, 'Practice answers are immutable after finishing'); END;
        CREATE TRIGGER practice_answer_insert_draft_only BEFORE INSERT ON practice_answers
        WHEN (SELECT state FROM practice_sessions WHERE id = NEW.session_id) <> 'draft'
        BEGIN SELECT RAISE(ABORT, 'Practice answers are immutable after finishing'); END;
        CREATE TRIGGER practice_answer_delete_draft_only BEFORE DELETE ON practice_answers
        WHEN (SELECT state FROM practice_sessions WHERE id = OLD.session_id) = 'complete'
        BEGIN SELECT RAISE(ABORT, 'Completed practice answers are retained'); END;
        CREATE TRIGGER practice_complete_retained BEFORE DELETE ON practice_sessions
        WHEN OLD.state = 'complete' BEGIN SELECT RAISE(ABORT, 'Completed practice is retained'); END;
        PRAGMA user_version = 9;
        """;
}
