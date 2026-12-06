using Avalonia.Media;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// Turns an income summary into what the pages draw: pie slices, legend lines and category tiles.
/// Known categories are sorted by amount; unknown ones follow, hatched, never shown as 0.
/// </summary>
public static class IncomeBreakdown
{
    public static IReadOnlyList<PieSlice> Slices(IncomeSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        return summary.Known.Select(pair => new PieSlice((double)Math.Max(pair.Value, 0m), CategoryColors.For(pair.Key))).ToList();
    }

    public static IReadOnlyList<LegendRowViewModel> Legend(IncomeSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var positiveTotal = summary.Known.Values.Where(value => value > 0m).Sum();
        var known = summary.Known
            .OrderByDescending(pair => pair.Value)
            .Select(pair => new LegendRowViewModel(
                UiText.CategoryName(pair.Key),
                UiText.Isk(pair.Value),
                positiveTotal > 0m && pair.Value > 0m ? UiText.Percent(pair.Value / positiveTotal) : "",
                CategoryColors.For(pair.Key),
                IsUnknown: false));
        var unknown = summary.Unknown.Select(category => new LegendRowViewModel(
            UiText.CategoryName(category), UiText.Unknown, "", CategoryColors.For(category), IsUnknown: true));

        LegendRowViewModel[] shared = summary.SharedCosts != 0m
            ? [new LegendRowViewModel(UiText.CourierCosts, UiText.Isk(summary.SharedCosts), "", CategoryColors.SharedCosts, IsUnknown: false)]
            : [];

        return [.. known, .. shared, .. unknown];
    }

    /// <summary>"All" first, then the nine categories in a fixed order so tiles never jump around.</summary>
    public static IReadOnlyList<CategoryTileViewModel> Tiles(IncomeSummary summary, IBrush allMarker)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var all = new CategoryTileViewModel(null, UiText.AllPayments, UiText.Isk(summary.KnownTotal), allMarker, isUnknown: false);
        var categories = Enum.GetValues<IncomeCategory>().Select(category => summary.Known.TryGetValue(category, out var value)
            ? new CategoryTileViewModel(category, UiText.CategoryName(category), UiText.Isk(value), CategoryColors.For(category), isUnknown: false)
            : new CategoryTileViewModel(category, UiText.CategoryName(category), UiText.Unknown, CategoryColors.For(category), isUnknown: true));

        return [all, .. categories];
    }
}
