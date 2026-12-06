namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// ESI shows only the current colonies, so each read replaces the character's colonies. Pins are configuration, not a
// production history; contents are kept only to show what the colonies hold.
internal static class V015Colonies
{
    public static Migration Migration { get; } = new(
        Version: 15,
        Name: "Colonies",
        Statements:
        [
            """
            CREATE TABLE colonies (
                character_id TEXT NOT NULL,
                planet_id INTEGER NOT NULL,
                solar_system_id INTEGER NOT NULL,
                planet_type TEXT NOT NULL,
                upgrade_level INTEGER NOT NULL,
                last_update TEXT NOT NULL,
                read_at TEXT NOT NULL,
                PRIMARY KEY (character_id, planet_id)
            ) STRICT;
            """,
            """
            CREATE TABLE colony_pins (
                character_id TEXT NOT NULL,
                planet_id INTEGER NOT NULL,
                pin_id INTEGER NOT NULL,
                type_id INTEGER NOT NULL,
                product_type_id INTEGER,
                schematic_id INTEGER,
                expiry_time TEXT,
                PRIMARY KEY (character_id, planet_id, pin_id)
            ) STRICT;
            """,
            """
            CREATE TABLE colony_contents (
                character_id TEXT NOT NULL,
                planet_id INTEGER NOT NULL,
                pin_id INTEGER NOT NULL,
                type_id INTEGER NOT NULL,
                amount INTEGER NOT NULL,
                PRIMARY KEY (character_id, planet_id, pin_id, type_id)
            ) STRICT;
            """,
        ]);
}
