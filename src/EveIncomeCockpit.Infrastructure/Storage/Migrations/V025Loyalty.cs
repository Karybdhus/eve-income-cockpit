namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// ESI only tells the current loyalty point balance, so every read is kept as a snapshot: points received show as
// the rise between two snapshots. A snapshot row of its own records reads where no corporation had points.
internal static class V025Loyalty
{
    public static Migration Migration { get; } = new(
        Version: 25,
        Name: "Loyalty point snapshots",
        Statements:
        [
            """
            CREATE TABLE loyalty_snapshots (
                character_id TEXT NOT NULL,
                observed_at TEXT NOT NULL,
                PRIMARY KEY (character_id, observed_at)
            ) STRICT;
            """,
            """
            CREATE TABLE loyalty_points (
                character_id TEXT NOT NULL,
                observed_at TEXT NOT NULL,
                corporation_id INTEGER NOT NULL,
                points INTEGER NOT NULL,
                PRIMARY KEY (character_id, observed_at, corporation_id),
                FOREIGN KEY (character_id, observed_at) REFERENCES loyalty_snapshots (character_id, observed_at)
            ) STRICT;
            """,
        ]);
}
