namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Used-up units leave no trace in ESI. They are recorded once, when a scan first shows them missing, so a later
// period keeps the day of the loss instead of moving it to the newest scan.
internal static class V014Consumption
{
    public static Migration Migration { get; } = new(
        Version: 14,
        Name: "Consumed goods",
        Statements:
        [
            """
            CREATE TABLE consumed_goods (
                record_id INTEGER PRIMARY KEY AUTOINCREMENT,
                type_id INTEGER NOT NULL,
                pool TEXT NOT NULL,
                quantity INTEGER NOT NULL,
                detected_at TEXT NOT NULL
            ) STRICT;
            """,
        ]);
}
