using EveIncomeCockpit.App.Contracts;

namespace EveIncomeCockpit.App.ViewModels.Contracts;

/// <summary>
/// One contract in the table. Unknown items say so instead of showing 0; the item content itself is only in the
/// detail, the table shows the kind of goods. Amounts are whole ISK so the columns stay readable.
/// </summary>
public sealed class ContractRowViewModel(ContractListRow row)
{
    public ContractListRow Row { get; } = row;

    public string Content { get; } = row.Content;

    public string Partner { get; } = row.Partner;

    public string Date { get; } = UiText.Date(row.Issued);

    public DateTimeOffset DateSort { get; } = row.Issued;

    public string Purpose { get; } = UiText.PurposeName(row.Purpose);

    // A payment that cannot be matched clearly is the only payment fact the price does not already tell.
    public string Status { get; } = row.IsPaymentConflict
        ? $"{UiText.StatusName(row.Status)} · {UiText.PaymentConflict}"
        : UiText.StatusName(row.Status);

    public string Characters { get; } = row.Characters;

    public string Amount { get; } = row.Amount is { } amount ? UiText.TableIsk(amount) : UiText.NotFetched;

    public decimal AmountSort { get; } = row.Amount ?? -1m;

    public string Goods { get; } = row.ItemsUnknown ? UiText.ItemsUnknown : row.Kind is { } kind ? UiText.ContentName(kind) : "";

    public string Collateral { get; } = row.Collateral is { } collateral ? UiText.TableIsk(collateral) : "";

    public decimal CollateralSort { get; } = row.Collateral ?? -1m;

    public string Costs { get; } = row.Costs != 0m ? UiText.TableIsk(row.Costs) : "";

    public decimal CostsSort { get; } = row.Costs;
}
