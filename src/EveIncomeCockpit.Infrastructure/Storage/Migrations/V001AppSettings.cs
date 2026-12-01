namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

internal static class V001AppSettings
{
    public static Migration Migration { get; } = new(
        Version: 1,
        Name: "App settings",
        Statements:
        [
            """
            CREATE TABLE app_settings (
                name TEXT PRIMARY KEY NOT NULL,
                value TEXT NOT NULL,
                updated_at TEXT NOT NULL
            ) STRICT;
            """,
        ]);
}
