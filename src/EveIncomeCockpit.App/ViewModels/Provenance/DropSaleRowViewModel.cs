using EveIncomeCockpit.App.Provenance;

namespace EveIncomeCockpit.App.ViewModels.Provenance;

/// <summary>
/// One sale of dropped units in the top list.
/// </summary>
public sealed class DropSaleRowViewModel(DropSaleRow row)
{
    public string Date { get; } = UiText.Date(row.At);

    public string Item { get; } = row.ItemName;

    public string Quantity { get; } = UiText.Quantity(row.Quantity);

    public string Revenue { get; } = UiText.ShortIsk(row.Revenue);
}
