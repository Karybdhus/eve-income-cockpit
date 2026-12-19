using EveIncomeCockpit.App.Provenance;

namespace EveIncomeCockpit.App.ViewModels.Provenance;

/// <summary>
/// One item owned today with its split by origin. Unknown cost or price says so instead of 0.
/// </summary>
public sealed class StockRowViewModel(StockRow row)
{
    public StockRow Row { get; } = row;

    public string Item { get; } = row.ItemName;

    public string Quantity { get; } = UiText.Quantity(row.Quantity);

    public long QuantitySort { get; } = row.Quantity;

    public double Opening { get; } = row.Opening;

    public double Bought { get; } = row.Bought;

    public double Dropped { get; } = row.Dropped;

    public double Produced { get; } = row.Produced;

    public double Unexplained { get; } = row.Unexplained;

    public string Split { get; } = UiText.OriginSplit(row);

    public string Cost { get; } = row.Cost is { } cost ? UiText.TableIsk(cost) : UiText.NoCostBasis;

    public decimal CostSort { get; } = row.Cost ?? -1m;

    public string Value { get; } = row.Value is { } value ? UiText.TableIsk(value) : UiText.NoPrice;

    public decimal ValueSort { get; } = row.Value ?? -1m;
}
