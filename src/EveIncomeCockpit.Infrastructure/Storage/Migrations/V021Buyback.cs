namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Item exchanges members sent to the corporation, kept apart from the personal contracts so they never become income;
// Janice appraisals never change, so each is read once; the rule is the corporation's, the names are public.
internal static class V021Buyback
{
    public static Migration Migration { get; } = new(
        Version: 21,
        Name: "Buyback check",
        Statements:
        [
            """
            CREATE TABLE corporation_contracts (
                contract_id INTEGER PRIMARY KEY,
                corporation_id INTEGER NOT NULL,
                issuer_id INTEGER NOT NULL,
                issuer_corporation_id INTEGER NOT NULL,
                status TEXT NOT NULL,
                price TEXT,
                date_issued TEXT NOT NULL,
                date_expired TEXT NOT NULL,
                start_location_id INTEGER,
                title TEXT NOT NULL,
                last_seen_at TEXT NOT NULL,
                items_state TEXT CHECK (items_state IN ('loaded', 'unavailable'))
            ) STRICT;
            """,
            """
            CREATE TABLE corporation_contract_items (
                contract_id INTEGER NOT NULL REFERENCES corporation_contracts (contract_id),
                record_id INTEGER NOT NULL,
                type_id INTEGER NOT NULL,
                quantity INTEGER NOT NULL,
                is_included INTEGER NOT NULL CHECK (is_included IN (0, 1)),
                PRIMARY KEY (contract_id, record_id)
            ) STRICT;
            """,
            """
            CREATE TABLE janice_appraisals (
                code TEXT PRIMARY KEY,
                raw_buy_value TEXT NOT NULL,
                price_share TEXT NOT NULL,
                market_id INTEGER,
                expires TEXT NOT NULL,
                read_at TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE buyback_rules (
                corporation_id INTEGER PRIMARY KEY,
                max_share TEXT NOT NULL,
                allowed_groups TEXT NOT NULL,
                blocked_groups TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE public_names (
                id INTEGER PRIMARY KEY,
                name TEXT NOT NULL
            ) STRICT;
            """,
        ]);
}
