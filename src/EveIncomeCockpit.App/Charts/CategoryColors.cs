using Avalonia.Media;

using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// One fixed colour per income category, so a category keeps its colour whatever else is shown.
/// The six series colours passed the colour-vision check on the dark chart surface; the last categories
/// share neutral tones until they become measurable and the palette is re-checked.
/// </summary>
public static class CategoryColors
{
    private static readonly Dictionary<IncomeCategory, IBrush> Brushes = new()
    {
        [IncomeCategory.Ratting] = Brush("#3987e5"),
        [IncomeCategory.Misc] = Brush("#d95926"),
        [IncomeCategory.PlanetaryIndustry] = Brush("#199e70"),
        [IncomeCategory.Mining] = Brush("#c98500"),
        [IncomeCategory.Loot] = Brush("#d55181"),
        [IncomeCategory.Salvage] = Brush("#0ca30c"),
        [IncomeCategory.TradeProfit] = Brush("#8a96a6"),
        [IncomeCategory.Hacking] = Brush("#8a96a6"),
        [IncomeCategory.Service] = Brush("#8a96a6"),
        [IncomeCategory.Industry] = Brush("#8a96a6"),
        [IncomeCategory.OpeningStockSale] = Brush("#8a96a6"),
    };

    /// <summary>Costs that belong to no category, such as courier rewards.</summary>
    public static IBrush SharedCosts { get; } = Brush("#8a96a6");

    public static IBrush For(IncomeCategory category)
    {
        return Brushes[category];
    }

    private static SolidColorBrush Brush(string hex)
    {
        return new SolidColorBrush(Color.Parse(hex));
    }
}
