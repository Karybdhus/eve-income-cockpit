namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Asset rows are versioned: a row is valid from the scan that added it until the scan that removed it,
// so every scan stores only its changes and any earlier scan (above all the opening one) can be rebuilt.
internal static class V007Assets
{
    public static Migration Migration { get; } = new(
        Version: 7,
        Name: "Assets, market orders, item types, prices and wealth snapshots",
        Statements:
        [
            """
            CREATE TABLE asset_scans (
                scan_id INTEGER PRIMARY KEY AUTOINCREMENT,
                character_id TEXT NOT NULL,
                observed_at TEXT NOT NULL,
                confirmed_at TEXT NOT NULL,
                is_opening INTEGER NOT NULL CHECK (is_opening IN (0, 1))
            ) STRICT;
            """,
            "CREATE INDEX asset_scans_character ON asset_scans (character_id, scan_id);",
            """
            CREATE TABLE asset_items (
                character_id TEXT NOT NULL,
                item_id INTEGER NOT NULL,
                type_id INTEGER NOT NULL,
                location_id INTEGER NOT NULL,
                location_kind TEXT NOT NULL,
                location_flag TEXT NOT NULL,
                quantity INTEGER NOT NULL,
                is_singleton INTEGER NOT NULL CHECK (is_singleton IN (0, 1)),
                is_blueprint_copy INTEGER NOT NULL CHECK (is_blueprint_copy IN (0, 1)),
                added_scan_id INTEGER NOT NULL REFERENCES asset_scans (scan_id),
                removed_scan_id INTEGER REFERENCES asset_scans (scan_id),
                PRIMARY KEY (character_id, item_id, added_scan_id)
            ) STRICT;
            """,
            "CREATE INDEX asset_items_current ON asset_items (character_id, removed_scan_id);",
            """
            CREATE TABLE market_orders (
                character_id TEXT NOT NULL,
                order_id INTEGER NOT NULL,
                type_id INTEGER NOT NULL,
                location_id INTEGER NOT NULL,
                is_buy INTEGER NOT NULL CHECK (is_buy IN (0, 1)),
                price TEXT NOT NULL,
                volume_remain INTEGER NOT NULL,
                volume_total INTEGER NOT NULL,
                escrow TEXT,
                issued TEXT NOT NULL,
                PRIMARY KEY (character_id, order_id)
            ) STRICT;
            """,
            """
            CREATE TABLE market_order_scans (
                character_id TEXT PRIMARY KEY,
                confirmed_at TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE item_types (
                type_id INTEGER PRIMARY KEY,
                group_id INTEGER NOT NULL,
                category_id INTEGER NOT NULL,
                meta_group_id INTEGER,
                name_en TEXT NOT NULL,
                name_de TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE item_groups (
                group_id INTEGER PRIMARY KEY,
                category_id INTEGER NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE location_names (
                location_id INTEGER PRIMARY KEY,
                name TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE jita_quotes (
                type_id INTEGER PRIMARY KEY,
                best_bid TEXT,
                best_ask TEXT,
                observed_at TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE ccp_average_prices (
                type_id INTEGER PRIMARY KEY,
                average_price TEXT NOT NULL,
                observed_at TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE wealth_snapshots (
                character_id TEXT NOT NULL,
                hour TEXT NOT NULL,
                observed_at TEXT NOT NULL,
                wallet TEXT,
                assets_total TEXT,
                assets_fallback TEXT,
                priced_stacks INTEGER,
                unpriced_stacks INTEGER,
                blueprint_copies INTEGER,
                buy_escrow TEXT,
                sell_pending TEXT,
                PRIMARY KEY (character_id, hour)
            ) STRICT;
            """,
            """
            CREATE TABLE wealth_snapshot_slices (
                character_id TEXT NOT NULL,
                hour TEXT NOT NULL,
                category TEXT NOT NULL,
                value TEXT NOT NULL,
                PRIMARY KEY (character_id, hour, category)
            ) STRICT;
            """,
        ]);
}
