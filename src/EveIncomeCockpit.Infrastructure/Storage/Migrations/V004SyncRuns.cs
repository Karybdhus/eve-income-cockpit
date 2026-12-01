namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

internal static class V004SyncRuns
{
    public static Migration Migration { get; } = new(
        Version: 4,
        Name: "Sync runs and steps",
        Statements:
        [
            """
            CREATE TABLE sync_runs (
                run_id INTEGER PRIMARY KEY,
                started_at TEXT NOT NULL,
                finished_at TEXT
            ) STRICT;
            """,
            """
            CREATE TABLE sync_steps (
                run_id INTEGER NOT NULL REFERENCES sync_runs (run_id),
                character_id TEXT NOT NULL,
                source_id TEXT NOT NULL,
                status TEXT NOT NULL,
                updated_at TEXT NOT NULL,
                error_kind TEXT,
                message TEXT,
                retry_at TEXT,
                PRIMARY KEY (run_id, character_id, source_id)
            ) STRICT;
            """,
            """
            CREATE TABLE character_sync (
                character_id TEXT PRIMARY KEY NOT NULL,
                last_complete_sync_at TEXT NOT NULL
            ) STRICT;
            """,
        ]);
}
