namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// The income categories. Unknown income is never put into <see cref="Misc"/> automatically.
/// </summary>
public enum IncomeCategory
{
    PlanetaryIndustry,
    Ratting,

    /// <summary>CONCORD's ISK payouts for incursion sites after the corporation tax. Loyalty points are no income.</summary>
    Incursions,
    Loot,
    Mining,
    Salvage,
    Hacking,
    TradeProfit,

    /// <summary>Profit of sold manufacturing and reaction output: receipt minus fees minus material and job costs.</summary>
    Industry,
    Service,
    Misc,

    /// <summary>
    /// Sold loyalty point store items: receipt minus fees minus the store's ISK and the recipe items. Loyalty points
    /// themselves are no income.
    /// </summary>
    LoyaltyStore,

    /// <summary>Sales of opening stock without a known purchase price: wealth turned into ISK, not trading.</summary>
    OpeningStockSale,

    /// <summary>
    /// A character outside trading selling what it bought itself (gear for PvP or PvE): its gain or loss counts, but
    /// it is no trading (user, 2026-12-22).
    /// </summary>
    Resale,
}
