namespace EveIncomeCockpit.Infrastructure.Loyalty;

/// <summary>The loyalty point balances and the stored store offers.</summary>
public sealed record LoyaltyStores(LoyaltyStore Balances, LoyaltyOfferStore Offers)
{
    public static LoyaltyStores Open(string databasePath)
    {
        return new LoyaltyStores(new LoyaltyStore(databasePath), new LoyaltyOfferStore(databasePath));
    }
}
