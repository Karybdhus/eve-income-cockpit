namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Most ESI answers come back unchanged (304). Keeping the bodies apart lets such an answer update only its expiry
// instead of writing the whole body again. Item types and groups are stored on their own once read, so their
// cached answers are dropped.
internal static class V024EsiCacheBodies
{
    public static Migration Migration { get; } = new(
        Version: 24,
        Name: "ESI cache bodies apart",
        Statements:
        [
            "DELETE FROM esi_cache WHERE cache_key LIKE 'public:/universe/types/%' OR cache_key LIKE 'public:/universe/groups/%';",
            """
            CREATE TABLE esi_cache_bodies (
                cache_key TEXT PRIMARY KEY NOT NULL,
                body TEXT NOT NULL
            ) STRICT;
            """,
            "INSERT INTO esi_cache_bodies (cache_key, body) SELECT cache_key, body FROM esi_cache;",
            """
            CREATE TABLE esi_cache_entries (
                cache_key TEXT PRIMARY KEY NOT NULL,
                etag TEXT,
                expires_at TEXT NOT NULL,
                last_modified TEXT,
                pages INTEGER NOT NULL CHECK (pages >= 1),
                fetched_at TEXT NOT NULL
            ) STRICT;
            """,
            """
            INSERT INTO esi_cache_entries (cache_key, etag, expires_at, last_modified, pages, fetched_at)
            SELECT cache_key, etag, expires_at, last_modified, pages, fetched_at FROM esi_cache;
            """,
            "DROP TABLE esi_cache;",
            "ALTER TABLE esi_cache_entries RENAME TO esi_cache;",
        ]);
}
