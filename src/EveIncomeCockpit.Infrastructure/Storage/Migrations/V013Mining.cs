namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// ESI lists the mining ledger for 30 days only, so every bucket once seen is kept. CCP corrects a bucket in place:
// a newer read replaces its quantity instead of adding to it.
internal static class V013Mining
{
    public static Migration Migration { get; } = new(
        Version: 13,
        Name: "Mining ledger",
        Statements:
        [
            """
            CREATE TABLE mining_ledger (
                character_id TEXT NOT NULL,
                date TEXT NOT NULL,
                solar_system_id INTEGER NOT NULL,
                type_id INTEGER NOT NULL,
                quantity INTEGER NOT NULL,
                last_seen TEXT NOT NULL,
                PRIMARY KEY (character_id, date, solar_system_id, type_id)
            ) STRICT;
            """,
        ]);
}
