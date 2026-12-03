namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Broker fees carry no reference in ESI; they are bound to an order version by the second it was issued.
// Every version of an order (each price change re-issues it) is kept, closed orders included, because ESI's
// order history only covers 90 days. Opening stock is valued once and frozen, so a later price move never
// rewrites what the stock was worth when the cockpit first saw it.
internal static class V009TradingEvidence
{
    public static Migration Migration { get; } = new(
        Version: 9,
        Name: "Order archive, opening valuation, drop and contract purpose decisions",
        Statements:
        [
            """
            CREATE TABLE market_order_archive (
                character_id TEXT NOT NULL,
                order_id INTEGER NOT NULL,
                issued TEXT NOT NULL,
                type_id INTEGER NOT NULL,
                location_id INTEGER NOT NULL,
                is_buy INTEGER NOT NULL CHECK (is_buy IN (0, 1)),
                price TEXT NOT NULL,
                volume_total INTEGER NOT NULL,
                PRIMARY KEY (character_id, order_id, issued)
            ) STRICT;
            """,
            """
            CREATE TABLE opening_valuations (
                type_id INTEGER PRIMARY KEY,
                unit_price TEXT NOT NULL,
                price_source TEXT NOT NULL,
                valued_at TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE contract_purpose_overrides (
                contract_id INTEGER PRIMARY KEY,
                purpose TEXT NOT NULL,
                decided_at TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE drop_decisions (
                type_id INTEGER NOT NULL,
                first_seen TEXT NOT NULL,
                quantity INTEGER NOT NULL,
                decision TEXT NOT NULL CHECK (decision IN ('confirmed', 'rejected')),
                decided_at TEXT NOT NULL,
                PRIMARY KEY (type_id, first_seen)
            ) STRICT;
            """,
        ]);
}
