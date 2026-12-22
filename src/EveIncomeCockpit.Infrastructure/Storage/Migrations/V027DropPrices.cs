namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// What the user paid for units that showed up without a purchase, such as in a direct trade; 0 marks a gift.
internal static class V027DropPrices
{
    public static Migration Migration { get; } = new(
        Version: 27,
        Name: "Drop prices",
        Statements:
        [
            """
            CREATE TABLE drop_prices (
                type_id INTEGER NOT NULL,
                first_seen TEXT NOT NULL,
                total_price TEXT NOT NULL,
                decided_at TEXT NOT NULL,
                PRIMARY KEY (type_id, first_seen)
            ) STRICT;
            """,
        ]);
}
