namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Structure type and system come with the structure lookup, the system's security from the public system route:
// together they give the material factor of a structure profile. The rig is the user's choice, kept per revision.
internal static class V020StructureFacts
{
    public static Migration Migration { get; } = new(
        Version: 20,
        Name: "Structure facts",
        Statements:
        [
            """
            CREATE TABLE structure_facts (
                structure_id INTEGER PRIMARY KEY,
                type_id INTEGER,
                solar_system_id INTEGER NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE system_security (
                system_id INTEGER PRIMARY KEY,
                security_status TEXT NOT NULL
            ) STRICT;
            """,
            "ALTER TABLE structure_profiles ADD COLUMN rig_tier INTEGER NOT NULL DEFAULT 0 CHECK (rig_tier IN (0, 1, 2));",
        ]);
}
