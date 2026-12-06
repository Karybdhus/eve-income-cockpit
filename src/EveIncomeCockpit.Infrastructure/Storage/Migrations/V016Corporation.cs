namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Corporation money is kept apart from the personal wallet so it can never count as personal income. The access
// table holds each character's latest role check; the page shows a corporation only while a check grants access.
internal static class V016Corporation
{
    public static Migration Migration { get; } = new(
        Version: 16,
        Name: "Corporation finances",
        Statements:
        [
            """
            CREATE TABLE corp_access (
                character_id TEXT NOT NULL PRIMARY KEY,
                corporation_id INTEGER NOT NULL,
                corporation_name TEXT NOT NULL,
                roles TEXT NOT NULL,
                opens_finances INTEGER NOT NULL,
                checked_at TEXT NOT NULL
            ) STRICT;
            """,
            """
            CREATE TABLE corp_divisions (
                corporation_id INTEGER NOT NULL,
                division INTEGER NOT NULL,
                name TEXT,
                balance TEXT,
                PRIMARY KEY (corporation_id, division)
            ) STRICT;
            """,
            """
            CREATE TABLE corp_journal (
                corporation_id INTEGER NOT NULL,
                division INTEGER NOT NULL,
                id INTEGER NOT NULL,
                date TEXT NOT NULL,
                ref_type TEXT NOT NULL,
                amount TEXT,
                first_party_id INTEGER,
                second_party_id INTEGER,
                description TEXT NOT NULL,
                PRIMARY KEY (corporation_id, division, id)
            ) STRICT;
            """,
        ]);
}
