namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Sessions are the user's own marks; ESI knows nothing of them. Members are frozen when the session is stored.
internal static class V017Sessions
{
    public static Migration Migration { get; } = new(
        Version: 17,
        Name: "Activity sessions",
        Statements:
        [
            """
            CREATE TABLE activity_sessions (
                session_id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                started_at TEXT NOT NULL,
                ended_at TEXT,
                members TEXT NOT NULL
            ) STRICT;
            """,
        ]);
}
