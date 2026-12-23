using Microsoft.Data.Sqlite;

namespace ExamPilotAI.Data.Migrations;

internal static class AddPracticeSourceMaterial
{
    internal static void Apply(SqliteCommand command)
    {
        // Both versions of the M4-R3 practice table were initially marked as schema 6.
        command.CommandText = """
            SELECT EXISTS (
                SELECT 1 FROM pragma_table_info('offline_practice_items') WHERE name = 'source_material_id'
            );
            """;
        if (Convert.ToInt64(command.ExecuteScalar()) == 0)
        {
            command.CommandText = """
                ALTER TABLE offline_practice_items
                    ADD COLUMN source_material_id INTEGER REFERENCES materials(id) ON DELETE SET NULL;

                WITH matches AS (
                    SELECT i.id AS item_id, MIN(m.id) AS material_id
                    FROM offline_practice_items i
                    JOIN study_topic_spans r ON r.topic_id = i.topic_id
                    JOIN material_pages p ON p.material_id = r.material_id AND p.position = r.page_position
                    JOIN materials m ON m.id = p.material_id AND m.subject_id = i.subject_id
                    WHERE m.name = i.filename AND p.page_number IS i.page
                        AND i.excerpt <> '' AND instr(p.text, i.excerpt) > 0
                    GROUP BY i.id
                    HAVING COUNT(DISTINCT m.id) = 1
                )
                UPDATE offline_practice_items AS i
                SET source_material_id = matches.material_id
                FROM matches
                WHERE matches.item_id = i.id;
                """;
            command.ExecuteNonQuery();
        }

        command.CommandText = "PRAGMA user_version = 7;";
        command.ExecuteNonQuery();
    }
}
