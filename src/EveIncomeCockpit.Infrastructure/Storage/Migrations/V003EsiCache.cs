namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

internal static class V003EsiCache
{
    public static Migration Migration { get; } = new(
        Version: 3,
        Name: "ESI response cache and rate limit blocks",
        Statements:
        [
            """
            CREATE TABLE esi_cache (
                cache_key TEXT PRIMARY KEY NOT NULL,
                body TEXT NOT NULL,
                etag TEXT,
                expires_at TEXT NOT NULL,
                last_modified TEXT,
                pages INTEGER NOT NULL CHECK (pages >= 1),
                fetched_at TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE esi_rate_blocks (
                rate_key TEXT PRIMARY KEY NOT NULL,
                blocked_until TEXT NOT NULL
            ) STRICT;
            """,
        ]);
}
