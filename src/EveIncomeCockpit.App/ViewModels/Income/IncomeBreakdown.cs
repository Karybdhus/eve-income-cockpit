using Avalonia.Media;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// Turns an income summary into what the pages draw: pie slices, legend lines and category tiles.
/// Known categories are sorted by amount; unknown ones follow, hatched, never shown as 0. Opening stock sales are
/// liquidation, not income: they get no slice and no share, only a line of their own below the income.
/// </summary>
public static class IncomeBreakdown
{
    public static IReadOnlyList<PieSlice> Slices(IncomeSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        return summary.Earned.Select(pair => new PieSlice((double)Math.Max(pair.Value, 0m), CategoryColors.For(pair.Key))).ToList();
    }

    public static IReadOnlyList<LegendRowViewModel> Legend(IncomeSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var positiveTotal = summary.Earned.Select(pair => pair.Value).Where(value => value > 0m).Sum();
        var known = summary.Earned
            .OrderByDescending(pair => pair.Value)
            .Select(pair => new LegendRowViewModel(
                UiText.CategoryName(pair.Key),
                UiText.ShortIsk(pair.Value),
                positiveTotal > 0m && pair.Value > 0m ? UiText.TablePercent(pair.Value / positiveTotal) : "",
                CategoryColors.For(pair.Key),
                IsUnknown: false,
                UiText.TableIsk(pair.Value)));
        var unknown = summary.Unknown.Where(IncomeSummary.IsEarned).Select(category => new LegendRowViewModel(
            UiText.CategoryName(category), UiText.NotFetched, "", CategoryColors.For(category), IsUnknown: true));

        LegendRowViewModel[] shared = summary.SharedCosts != 0m
            ? [new LegendRowViewModel(UiText.CourierCosts, UiText.ShortIsk(summary.SharedCosts), "", CategoryColors.SharedCosts, IsUnknown: false, UiText.TableIsk(summary.SharedCosts))]
            : [];

        LegendRowViewModel[] liquidation = summary.Liquidation is { } sold && sold != 0m
            ? [new LegendRowViewModel(UiText.LiquidationOutsideTotal, UiText.ShortIsk(sold), "", CategoryColors.For(IncomeCategory.OpeningStockSale), IsUnknown: false, UiText.TableIsk(sold))]
            : [];

        return [.. known, .. shared, .. unknown, .. liquidation];
    }

    /// <summary>"All" first, then the nine categories in a fixed order so tiles never jump around.</summary>
    public static IReadOnlyList<CategoryTileViewModel> Tiles(IncomeSummary summary, IBrush allMarker)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var all = new CategoryTileViewModel(null, UiText.AllPayments, UiText.Isk(summary.KnownTotal), allMarker, isUnknown: false);
        var categories = Enum.GetValues<IncomeCategory>().Select(category => summary.Known.TryGetValue(category, out var value)
            ? new CategoryTileViewModel(category, TileName(category), UiText.Isk(value), CategoryColors.For(category), isUnknown: false) { Hint = TileHint(category) }
            : new CategoryTileViewModel(category, TileName(category), UiText.NotFetched, CategoryColors.For(category), isUnknown: true) { Hint = TileHint(category) });

        return [all, .. categories];
    }

    // Only trading lists far more money than its tile shows, because goods are bought and sold in full.
    private static string TileHint(IncomeCategory category)
    {
        return category == IncomeCategory.TradeProfit ? UiText.TradingTileHint : "";
    }

    // The tile still filters the list, but its name says that the "all" total leaves it out.
    private static string TileName(IncomeCategory category)
    {
        return IncomeSummary.IsEarned(category) ? UiText.CategoryName(category) : UiText.LiquidationTile;
    }
}
