namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// ESI lists industry jobs only for about 30 days, so a job once seen is kept and updated to its newest state.
// The blueprint list is the current library: each successful read replaces the character's rows.
// Efficiencies seen per blueprint item are kept for good: a consumed copy keeps the ME its jobs ran with.
// Structure profiles are private user data; every edit adds a revision, so finished jobs keep their factor.
internal static class V012Industry
{
    public static Migration Migration { get; } = new(
        Version: 12,
        Name: "Industry jobs, blueprint library and structure profiles",
        Statements:
        [
            """
            CREATE TABLE industry_jobs (
                job_id INTEGER PRIMARY KEY,
                character_id TEXT NOT NULL,
                installer_id INTEGER NOT NULL,
                activity_id INTEGER NOT NULL,
                status TEXT NOT NULL,
                blueprint_id INTEGER NOT NULL,
                blueprint_type_id INTEGER NOT NULL,
                blueprint_location_id INTEGER NOT NULL,
                facility_id INTEGER NOT NULL,
                station_id INTEGER NOT NULL,
                output_location_id INTEGER NOT NULL,
                runs INTEGER NOT NULL,
                licensed_runs INTEGER,
                probability TEXT,
                product_type_id INTEGER,
                cost TEXT,
                successful_runs INTEGER,
                completed_character_id INTEGER,
                start_date TEXT NOT NULL,
                end_date TEXT NOT NULL,
                duration INTEGER NOT NULL,
                pause_date TEXT,
                completed_date TEXT,
                last_seen TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE blueprints (
                character_id TEXT NOT NULL,
                item_id INTEGER NOT NULL,
                type_id INTEGER NOT NULL,
                location_id INTEGER NOT NULL,
                location_flag TEXT NOT NULL,
                quantity INTEGER NOT NULL,
                material_efficiency INTEGER NOT NULL,
                time_efficiency INTEGER NOT NULL,
                runs INTEGER NOT NULL,
                PRIMARY KEY (character_id, item_id)
            ) STRICT;
            """,
            """
            CREATE TABLE blueprint_efficiencies (
                item_id INTEGER NOT NULL,
                type_id INTEGER NOT NULL,
                material_efficiency INTEGER NOT NULL,
                time_efficiency INTEGER NOT NULL,
                is_copy INTEGER NOT NULL CHECK (is_copy IN (0, 1)),
                first_seen TEXT NOT NULL,
                last_seen TEXT NOT NULL,
                PRIMARY KEY (item_id, material_efficiency, time_efficiency)
            ) STRICT;
            """,
            """
            CREATE TABLE structure_profiles (
                profile_id TEXT NOT NULL,
                revision INTEGER NOT NULL,
                name TEXT NOT NULL,
                facility_id INTEGER,
                material_factor TEXT,
                product_type_ids TEXT NOT NULL,
                automatic INTEGER NOT NULL CHECK (automatic IN (0, 1)),
                archived INTEGER NOT NULL CHECK (archived IN (0, 1)),
                valid_from TEXT NOT NULL,
                saved_at TEXT NOT NULL,
                system TEXT NOT NULL,
                structure_type TEXT NOT NULL,
                rigs TEXT NOT NULL,
                note TEXT NOT NULL,
                PRIMARY KEY (profile_id, revision)
            ) STRICT;
            """,
            """
            CREATE TABLE blueprint_scans (
                character_id TEXT PRIMARY KEY,
                read_at TEXT NOT NULL
            ) STRICT;
            """,
        ]);
}
