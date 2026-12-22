namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Where the units of a sale came from.
/// </summary>
public enum SaleKind
{
    /// <summary>Every unit came from a market or contract purchase.</summary>
    Trade,

    /// <summary>Every unit was opening stock: its real sale price minus fees is its own income, not trading.</summary>
    OpeningStock,

    /// <summary>Every unit was a confirmed drop: the whole price minus fees is loot.</summary>
    Drop,

    /// <summary>The units came from lots of different origins.</summary>
    Mixed,

    /// <summary>The sale is not in the provenance or used a purchase without a unit price, so the profit is unknown.</summary>
    UnknownBasis,

    /// <summary>Every unit came from an own manufacturing or reaction job.</summary>
    Industry,

    /// <summary>No lot covers the units: they came in later without a receipt (mined, harvested, looted).</summary>
    OwnProduction,

    /// <summary>Every unit was bought in a loyalty point store.</summary>
    LoyaltyStore,

    /// <summary>Every unit was bought by the seller itself, a character outside trading: resold gear, not trading.</summary>
    Resale,
}
