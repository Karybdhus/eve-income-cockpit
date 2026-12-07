namespace EveIncomeCockpit.Infrastructure.Buyback;

/// <summary>The stores of the buyback check, opened together.</summary>
public sealed record BuybackStores(CorporationContractStore Contracts, AppraisalStore Appraisals, BuybackRuleStore Rules, PublicNameStore Names)
{
    public static BuybackStores Open(string databasePath, TimeProvider clock)
    {
        return new BuybackStores(new CorporationContractStore(databasePath), new AppraisalStore(databasePath, clock), new BuybackRuleStore(databasePath),
            new PublicNameStore(databasePath));
    }
}
