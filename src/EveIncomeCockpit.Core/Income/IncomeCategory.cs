namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// The ten income categories. Unknown income is never put into <see cref="Misc"/> automatically.
/// </summary>
public enum IncomeCategory
{
    PlanetaryIndustry,
    Ratting,
    Loot,
    Mining,
    Salvage,
    Hacking,
    TradeProfit,
    Service,
    Misc,

    /// <summary>Sales of opening stock without a known purchase price: wealth turned into ISK, not trading.</summary>
    OpeningStockSale,
}
