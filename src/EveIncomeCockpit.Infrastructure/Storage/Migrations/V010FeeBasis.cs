namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Only today's skill levels and standings are known; ESI keeps no history of them. The standings are stored
// as a complete snapshot per character, so a missing corporation means neutral, not unknown.
internal static class V010FeeBasis
{
    public static Migration Migration { get; } = new(
        Version: 10,
        Name: "Fee basis: trading skills, NPC standings and station owners",
        Statements:
        [
            """
            CREATE TABLE fee_basis (
                character_id TEXT PRIMARY KEY,
                broker_relations INTEGER NOT NULL CHECK (broker_relations BETWEEN 0 AND 5),
                advanced_broker_relations INTEGER NOT NULL CHECK (advanced_broker_relations BETWEEN 0 AND 5),
                accounting INTEGER NOT NULL CHECK (accounting BETWEEN 0 AND 5),
                read_at TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE npc_standings (
                character_id TEXT NOT NULL,
                from_id INTEGER NOT NULL,
                standing TEXT NOT NULL,
                PRIMARY KEY (character_id, from_id)
            ) STRICT;
            """,
            """
            CREATE TABLE station_owners (
                station_id INTEGER PRIMARY KEY,
                corporation_id INTEGER NOT NULL,
                faction_id INTEGER
            ) STRICT;
            """,
        ]);
}
