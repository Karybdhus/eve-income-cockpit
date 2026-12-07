namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// A structure a character may not dock at answers 403, and every such answer counts against the ESI error limit.
// The miss is kept per character, so the structure is only asked again after a while.
internal static class V019StructureNameMisses
{
    public static Migration Migration { get; } = new(
        Version: 19,
        Name: "Structure name misses",
        Statements:
        [
            """
            CREATE TABLE structure_name_misses (
                location_id INTEGER NOT NULL,
                character_id TEXT NOT NULL,
                missed_at TEXT NOT NULL,
                PRIMARY KEY (location_id, character_id)
            ) STRICT;
            """,
        ]);
}
