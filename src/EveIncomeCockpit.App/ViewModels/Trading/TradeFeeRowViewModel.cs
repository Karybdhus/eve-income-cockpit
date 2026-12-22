using EveIncomeCockpit.App.Trading;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// One fee in the list of fees, with the order it was paid for and the part that counts as a running cost.
/// </summary>
public sealed class TradeFeeRowViewModel(TradeFeeRow row)
{
    public string At { get; } = UiText.DateTime(row.At);

    public DateTimeOffset AtSort { get; } = row.At;

    public string Character { get; } = row.CharacterName;

    public string Item { get; } = row.ItemName;

    public string Occasion { get; } = UiText.FeeOccasion(row.Kind);

    public string Quantity { get; } = row.Quantity is { } units ? UiText.Quantity(units) : "";

    public long QuantitySort { get; } = row.Quantity ?? 0;

    public string Paid { get; } = UiText.TableIsk(row.Paid);

    public decimal PaidSort { get; } = row.Paid;

    public string Running { get; } = UiText.TableIsk(row.Running);

    public decimal RunningSort { get; } = row.Running;
}
