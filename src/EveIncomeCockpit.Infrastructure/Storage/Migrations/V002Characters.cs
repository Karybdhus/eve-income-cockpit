namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

internal static class V002Characters
{
    public static Migration Migration { get; } = new(
        Version: 2,
        Name: "Characters and enabled modules",
        Statements:
        [
            """
            CREATE TABLE characters (
                character_id TEXT PRIMARY KEY NOT NULL,
                name TEXT NOT NULL,
                owner_hash TEXT NOT NULL,
                granted_scopes TEXT NOT NULL,
                is_connected INTEGER NOT NULL CHECK (is_connected IN (0, 1)),
                connected_at TEXT NOT NULL,
                access_token_cipher BLOB,
                refresh_token_cipher BLOB,
                access_token_expires_at TEXT
            ) STRICT;
            """,
            """
            CREATE TABLE character_modules (
                character_id TEXT NOT NULL REFERENCES characters (character_id),
                module TEXT NOT NULL,
                enabled_at TEXT NOT NULL,
                PRIMARY KEY (character_id, module)
            ) STRICT;
            """,
        ]);
}
