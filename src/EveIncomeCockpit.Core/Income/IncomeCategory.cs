namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// The nine income categories. Unknown income is never put into <see cref="Misc"/> automatically.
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
}
