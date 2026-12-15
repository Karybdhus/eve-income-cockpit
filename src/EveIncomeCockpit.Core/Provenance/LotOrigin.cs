namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Where a quantity of items came from. Origin is separate from the nine income categories: a market purchase
/// is trade, opening stock is old wealth, a drop is loot.
/// </summary>
public enum LotOrigin
{
    /// <summary>Owned before the cockpit's history starts; valued once at the price of the first sync.</summary>
    OpeningStock,

    MarketPurchase,

    /// <summary>Bought through a paid item exchange of a single item type.</summary>
    ContractPurchase,

    /// <summary>A confirmed drop: it cost nothing, so its whole sale price minus fees is profit.</summary>
    Drop,

    /// <summary>Delivered by an own manufacturing or reaction job; costs its consumed materials and job fees.</summary>
    Industry,

    /// <summary>Mined by an own character according to CCP's mining ledger; it cost nothing.</summary>
    Mining,

    /// <summary>Bought in a loyalty point store: costs the store's ISK and the required items, the points cost nothing.</summary>
    LoyaltyStore,
}
