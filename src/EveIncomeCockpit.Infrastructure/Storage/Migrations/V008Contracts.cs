namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// A contract seen by several own characters is one row; each observer keeps when it last saw it, because
// ESI only lists recent contracts and older ones must stay in the local archive.
internal static class V008Contracts
{
    public static Migration Migration { get; } = new(
        Version: 8,
        Name: "Personal contracts and their items",
        Statements:
        [
            """
            CREATE TABLE contracts (
                contract_id INTEGER PRIMARY KEY,
                type TEXT NOT NULL,
                status TEXT NOT NULL,
                issuer_id INTEGER NOT NULL,
                issuer_corporation_id INTEGER NOT NULL,
                assignee_id INTEGER NOT NULL,
                acceptor_id INTEGER NOT NULL,
                for_corporation INTEGER NOT NULL CHECK (for_corporation IN (0, 1)),
                price TEXT,
                reward TEXT,
                collateral TEXT,
                date_issued TEXT NOT NULL,
                date_expired TEXT NOT NULL,
                date_completed TEXT,
                start_location_id INTEGER,
                title TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE contract_observers (
                character_id TEXT NOT NULL,
                contract_id INTEGER NOT NULL REFERENCES contracts (contract_id),
                last_seen_at TEXT NOT NULL,
                PRIMARY KEY (character_id, contract_id)
            ) STRICT;
            """,
            """
            CREATE TABLE contract_item_reads (
                contract_id INTEGER PRIMARY KEY REFERENCES contracts (contract_id),
                state TEXT NOT NULL CHECK (state IN ('loaded', 'unavailable')),
                status_at_read TEXT NOT NULL,
                read_at TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE contract_items (
                contract_id INTEGER NOT NULL REFERENCES contracts (contract_id),
                record_id INTEGER NOT NULL,
                type_id INTEGER NOT NULL,
                quantity INTEGER NOT NULL,
                is_included INTEGER NOT NULL CHECK (is_included IN (0, 1)),
                PRIMARY KEY (contract_id, record_id)
            ) STRICT;
            """,
            """
            CREATE TABLE contract_scans (
                character_id TEXT PRIMARY KEY,
                confirmed_at TEXT NOT NULL
            ) STRICT;
            """,
        ]);
}
