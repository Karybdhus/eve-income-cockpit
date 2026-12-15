namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Store offers change over time, so each fetch that changed a store's offers is kept as a set of its own: a purchase
// is matched against the offers valid at its time. An empty set records a corporation without a store.
internal static class V026LoyaltyOffers
{
    public static Migration Migration { get; } = new(
        Version: 26,
        Name: "Loyalty store offers",
        Statements:
        [
            """
            CREATE TABLE loyalty_offer_sets (
                corporation_id INTEGER NOT NULL,
                fetched_at TEXT NOT NULL,
                PRIMARY KEY (corporation_id, fetched_at)
            ) STRICT;
            """,
            """
            CREATE TABLE loyalty_offers (
                corporation_id INTEGER NOT NULL,
                fetched_at TEXT NOT NULL,
                offer_id INTEGER NOT NULL,
                type_id INTEGER NOT NULL,
                quantity INTEGER NOT NULL,
                lp_cost INTEGER NOT NULL,
                isk_cost TEXT NOT NULL,
                required_items TEXT NOT NULL,
                PRIMARY KEY (corporation_id, fetched_at, offer_id),
                FOREIGN KEY (corporation_id, fetched_at) REFERENCES loyalty_offer_sets (corporation_id, fetched_at)
            ) STRICT;
            """,
        ]);
}
