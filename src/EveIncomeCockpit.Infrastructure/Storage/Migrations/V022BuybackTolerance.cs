namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Without a read Janice appraisal a buyback is valued at today's Jita buy orders; the tolerance absorbs the price
// movement since the contract was made and is the corporation's choice.
internal static class V022BuybackTolerance
{
    public static Migration Migration { get; } = new(
        Version: 22,
        Name: "Buyback tolerance",
        Statements:
        [
            "ALTER TABLE buyback_rules ADD COLUMN tolerance TEXT NOT NULL DEFAULT '0.02';",
        ]);
}
