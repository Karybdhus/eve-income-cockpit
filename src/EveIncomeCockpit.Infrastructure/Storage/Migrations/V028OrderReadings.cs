namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Units left, range and state of each order over time, to tell which order a purchase filled. The units of an order
// only go down, so one row per number of units is enough. The open orders already stored become the first readings;
// ESI caches them for 20 minutes, so they may be that much older than the time they were read.
internal static class V028OrderReadings
{
    public static Migration Migration { get; } = new(
        Version: 28,
        Name: "Order readings",
        Statements:
        [
            """
            CREATE TABLE market_order_readings (
                character_id TEXT NOT NULL,
                order_id INTEGER NOT NULL,
                state TEXT NOT NULL CHECK (state IN ('open', 'cancelled', 'expired')),
                volume_remain INTEGER NOT NULL,
                order_range TEXT,
                first_seen TEXT NOT NULL,
                last_seen TEXT NOT NULL,
                PRIMARY KEY (character_id, order_id, state, volume_remain)
            ) STRICT;
            """,
            """
            INSERT INTO market_order_readings
            SELECT o.character_id, o.order_id, 'open', o.volume_remain, NULL, s.read_at, s.read_at
            FROM market_orders o
            JOIN (SELECT character_id, strftime('%Y-%m-%dT%H:%M:%fZ', confirmed_at, '-20 minutes') AS read_at FROM market_order_scans) s
                ON s.character_id = o.character_id;
            """,
        ]);
}
