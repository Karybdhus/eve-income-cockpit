using EveIncomeCockpit.App.Trading;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// One line of the top or bottom list: item, profit and margin.
/// </summary>
public sealed class RankedItemViewModel(TradeItemRow row)
{
    public string Item { get; } = row.ItemName;

    public string Profit { get; } = UiText.ShortIsk(row.Profit ?? 0m);

    public string Margin { get; } = row.MarginPercent is { } percent ? UiText.Percent(percent / 100m) : "";

    public bool IsLoss { get; } = row.Profit < 0m;
}
