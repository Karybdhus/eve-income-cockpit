using EveIncomeCockpit.App.Provenance;

namespace EveIncomeCockpit.App.ViewModels.Provenance;

/// <summary>
/// A choice of the origin filter: all items, or only items holding units of one origin.
/// </summary>
public sealed record OriginFilterOption(string Label, Func<StockRow, bool> Matches)
{
    public static IReadOnlyList<OriginFilterOption> All =>
    [
        new(UiText.AllOrigins, _ => true),
        new(UiText.OpeningStockValue, row => row.Opening > 0),
        new(UiText.PurchaseLots, row => row.Bought > 0),
        new(UiText.ConfirmedDrops, row => row.Dropped > 0),
        new(UiText.OwnProduction, row => row.Produced > 0),
        new(UiText.UnexplainedStock, row => row.Unexplained > 0),
    ];

    public override string ToString()
    {
        return Label;
    }
}
