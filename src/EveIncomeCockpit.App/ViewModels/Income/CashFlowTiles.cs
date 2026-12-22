using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// The tiles of the income and the expense view: the total first, then every group in a fixed order. A group without a
/// payment is 0 only where the stored journal covers the period, otherwise it was not fetched.
/// </summary>
public static class CashFlowTiles
{
    public static IReadOnlyList<CategoryTileViewModel> Income(IncomeReportResult result)
    {
        return [Total(result, CashFlowSide.Income, UiText.AllIncome), .. Groups(result, CashFlowSide.Income), Group(result, CashFlowGroup.Unresolved, UiText.UnresolvedTile)];
    }

    public static IReadOnlyList<CategoryTileViewModel> Expenses(IncomeReportResult result)
    {
        return [Total(result, CashFlowSide.Expense, UiText.AllExpenses), .. Groups(result, CashFlowSide.Expense)];
    }

    private static CategoryTileViewModel Total(IncomeReportResult result, CashFlowSide side, string name)
    {
        ArgumentNullException.ThrowIfNull(result);

        var isKnown = result.IsCovered || result.CashFlow.Groups.Count > 0;

        return new CategoryTileViewModel(
            null, name, isKnown ? UiText.Isk(result.CashFlow.TotalOf(side)) : UiText.NotFetched, SeriesPalette.Grey, !isKnown);
    }

    private static IEnumerable<CategoryTileViewModel> Groups(IncomeReportResult result, CashFlowSide side)
    {
        return Enum.GetValues<CashFlowGroup>()
            .Where(group => CashFlow.SideOf(group) == side)
            .Select(group => Group(result, group, UiText.CashFlowGroupName(group)));
    }

    private static CategoryTileViewModel Group(IncomeReportResult result, CashFlowGroup group, string name)
    {
        var isKnown = result.CashFlow.Groups.TryGetValue(group, out var amount) || result.IsCovered;

        return new CategoryTileViewModel(null, name, isKnown ? UiText.Isk(amount) : UiText.NotFetched, CashFlowColors.For(group), !isKnown)
        {
            Group = group,
        };
    }
}
