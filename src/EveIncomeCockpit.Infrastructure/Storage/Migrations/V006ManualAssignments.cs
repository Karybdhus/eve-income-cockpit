namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

internal static class V006ManualAssignments
{
    public static Migration Migration { get; } = new(
        Version: 6,
        Name: "Manual assignments of journal entries",
        Statements:
        [
            """
            CREATE TABLE journal_assignments (
                character_id TEXT NOT NULL,
                ref_id INTEGER NOT NULL,
                kind TEXT NOT NULL,
                category TEXT,
                assigned_at TEXT NOT NULL,
                PRIMARY KEY (character_id, ref_id)
            ) STRICT;
            """,
        ]);
}
