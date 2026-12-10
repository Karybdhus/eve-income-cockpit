namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Researched blueprint originals are priced from public contracts at exactly their ME/TE. Only the lowest offer per
// owned type and research level is kept, replaced as a whole by each snapshot read.
internal static class V025BlueprintOffers
{
    public static Migration Migration { get; } = new(
        Version: 25,
        Name: "Blueprint contract offers",
        Statements:
        [
            """
            CREATE TABLE blueprint_offers (
                type_id INTEGER NOT NULL,
                material_efficiency INTEGER NOT NULL,
                time_efficiency INTEGER NOT NULL,
                price TEXT NOT NULL,
                PRIMARY KEY (type_id, material_efficiency, time_efficiency)
            ) STRICT;
            """,
            """
            CREATE TABLE blueprint_offer_reads (
                id INTEGER PRIMARY KEY CHECK (id = 1),
                read_at TEXT NOT NULL
            ) STRICT;
            """,
        ]);
}
