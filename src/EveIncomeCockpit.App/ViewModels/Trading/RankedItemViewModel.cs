using EveIncomeCockpit.App.Trading;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// One line of the top or bottom list: item, units sold, trading profit and markup (opening stock units left out).
/// </summary>
public sealed class RankedItemViewModel(TradeItemRow row)
{
    public string Item { get; } = row.ItemName;

    public string Quantity { get; } = UiText.Quantity(row.Quantity);

    public string Profit { get; } = UiText.ShortIsk(row.TradeProfit ?? 0m);

    public string Markup { get; } = row.TradeMarkupPercent is { } percent ? UiText.CappedTablePercent(percent / 100m) : UiText.NoMarkup;
}
