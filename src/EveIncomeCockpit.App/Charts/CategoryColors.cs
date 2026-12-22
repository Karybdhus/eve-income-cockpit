using Avalonia.Media;

using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// One fixed colour per income category, so a category keeps its colour whatever else is shown. Every activity has
/// its own hue but hacking; categories that are no activity of their own (opening stock, miscellaneous, services) are grey.
/// </summary>
public static class CategoryColors
{
    private static readonly Dictionary<IncomeCategory, IBrush> Brushes = new()
    {
        [IncomeCategory.Ratting] = SeriesPalette.Blue,
        [IncomeCategory.TradeProfit] = SeriesPalette.Orange,
        [IncomeCategory.PlanetaryIndustry] = SeriesPalette.Aqua,
        [IncomeCategory.Mining] = SeriesPalette.Yellow,
        [IncomeCategory.Loot] = SeriesPalette.Magenta,
        [IncomeCategory.Salvage] = SeriesPalette.Green,
        [IncomeCategory.Industry] = SeriesPalette.Violet,
        [IncomeCategory.Incursions] = SeriesPalette.Red,

        // The LP store turns the points of incursions and missions into ISK, so it shares the incursions' hue.
        [IncomeCategory.LoyaltyStore] = SeriesPalette.Red,

        // Hacking is only ever assigned by hand and shares the hue of salvage, the other exploration income: the palette has eight hues.
        [IncomeCategory.Hacking] = SeriesPalette.Green,
        [IncomeCategory.OpeningStockSale] = SeriesPalette.LightGrey,

        // Resold gear of characters outside trading is no activity of its own either.
        [IncomeCategory.Resale] = SeriesPalette.LightGrey,
        [IncomeCategory.Misc] = SeriesPalette.Grey,
        [IncomeCategory.Service] = SeriesPalette.DarkGrey,
    };

    /// <summary>Costs that belong to no category, such as courier rewards.</summary>
    public static IBrush SharedCosts => SeriesPalette.DarkGrey;

    public static IBrush For(IncomeCategory category)
    {
        return Brushes[category];
    }
}
