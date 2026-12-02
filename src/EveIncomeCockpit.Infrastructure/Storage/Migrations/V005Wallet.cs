namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// ISK amounts are stored as exact decimal text, never as floating point.
internal static class V005Wallet
{
    public static Migration Migration { get; } = new(
        Version: 5,
        Name: "Wallet balance, journal and transactions",
        Statements:
        [
            """
            CREATE TABLE wallet_balances (
                character_id TEXT NOT NULL,
                observed_at TEXT NOT NULL,
                balance TEXT NOT NULL,
                PRIMARY KEY (character_id, observed_at)
            ) STRICT;
            """,
            """
            CREATE TABLE wallet_journal (
                character_id TEXT NOT NULL,
                ref_id INTEGER NOT NULL,
                date TEXT NOT NULL,
                ref_type TEXT NOT NULL,
                amount TEXT,
                balance TEXT,
                first_party_id INTEGER,
                second_party_id INTEGER,
                context_id INTEGER,
                context_id_type TEXT,
                description TEXT NOT NULL,
                reason TEXT,
                tax TEXT,
                tax_receiver_id INTEGER,
                PRIMARY KEY (character_id, ref_id)
            ) STRICT;
            """,
            "CREATE INDEX wallet_journal_date ON wallet_journal (date);",
            """
            CREATE TABLE wallet_transactions (
                character_id TEXT NOT NULL,
                transaction_id INTEGER NOT NULL,
                date TEXT NOT NULL,
                type_id INTEGER NOT NULL,
                quantity INTEGER NOT NULL,
                unit_price TEXT NOT NULL,
                client_id INTEGER NOT NULL,
                location_id INTEGER NOT NULL,
                is_buy INTEGER NOT NULL CHECK (is_buy IN (0, 1)),
                is_personal INTEGER NOT NULL CHECK (is_personal IN (0, 1)),
                journal_ref_id INTEGER NOT NULL,
                PRIMARY KEY (character_id, transaction_id)
            ) STRICT;
            """,
        ]);
}
