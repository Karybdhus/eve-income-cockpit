using EveIncomeCockpit.App.Trading;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// One line of the top or bottom list: item, units sold, trading profit and margin (opening stock units left out).
/// </summary>
public sealed class RankedItemViewModel(TradeItemRow row)
{
    public string Item { get; } = row.ItemName;

    public string Quantity { get; } = UiText.Quantity(row.Quantity) + UiText.UnitsMark;

    public string Profit { get; } = UiText.ShortIsk(row.TradeProfit ?? 0m);

    public string Margin { get; } = row.TradeMarginPercent is { } percent ? UiText.CappedPercent(percent / 100m) : "";

    public bool IsLoss { get; } = row.TradeProfit < 0m;
}
