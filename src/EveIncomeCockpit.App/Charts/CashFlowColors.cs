using Avalonia.Media;

using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// One fixed colour per cash flow group, unique within the income and within the expense view. Activities keep the
/// hue they have as an income category; leftovers are grey.
/// </summary>
public static class CashFlowColors
{
    public static IBrush For(CashFlowGroup group)
    {
        return group switch
        {
            CashFlowGroup.MarketSales or CashFlowGroup.Purchases => SeriesPalette.Orange,
            CashFlowGroup.ContractSales or CashFlowGroup.CourierRewards => SeriesPalette.Green,
            CashFlowGroup.Ratting or CashFlowGroup.Skills => SeriesPalette.Blue,
            CashFlowGroup.Incursions or CashFlowGroup.Taxes => SeriesPalette.Red,
            CashFlowGroup.Rewards or CashFlowGroup.Fees => SeriesPalette.Yellow,
            CashFlowGroup.Industry => SeriesPalette.Violet,
            CashFlowGroup.PlanetaryIndustry => SeriesPalette.Aqua,
            CashFlowGroup.Donations => SeriesPalette.Magenta,
            CashFlowGroup.Unresolved => SeriesPalette.LightGrey,
            _ => SeriesPalette.DarkGrey,
        };
    }
}
