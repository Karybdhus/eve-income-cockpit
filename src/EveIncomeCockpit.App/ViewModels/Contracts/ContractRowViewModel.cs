using EveIncomeCockpit.App.Contracts;

namespace EveIncomeCockpit.App.ViewModels.Contracts;

/// <summary>
/// One contract in the table. Unproven payments and unknown items say so instead of showing 0; the item content
/// itself is only in the detail, the table shows the kind of goods.
/// </summary>
public sealed class ContractRowViewModel(ContractListRow row)
{
    public ContractListRow Row { get; } = row;

    public string Content { get; } = row.Content;

    public string Partner { get; } = row.Partner;

    public string Date { get; } = UiText.Date(row.Issued);

    public DateTimeOffset DateSort { get; } = row.Issued;

    public string Purpose { get; } = UiText.PurposeName(row.Purpose);

    public string Status { get; } = UiText.StatusName(row.Status);

    public string Characters { get; } = row.Characters;

    public string Amount { get; } = row.Amount is { } amount ? UiText.Isk(amount) : UiText.Unknown;

    public decimal AmountSort { get; } = row.Amount ?? -1m;

    public string Paid { get; } = row.IsPaymentConflict ? UiText.PaymentConflict
        : row.Paid is { } paid ? UiText.Isk(paid)
        : row.IsPending ? UiText.PaymentOpen : "";

    public decimal PaidSort { get; } = row.Paid ?? -1m;

    public string Goods { get; } = row.ItemsUnknown ? UiText.ItemsUnknown : row.Kind is { } kind ? UiText.ContentName(kind) : "";

    public string Collateral { get; } = row.Collateral is { } collateral ? UiText.Isk(collateral) : "";

    public decimal CollateralSort { get; } = row.Collateral ?? -1m;

    public string Costs { get; } = row.Costs != 0m ? UiText.Isk(row.Costs) : "";

    public decimal CostsSort { get; } = row.Costs;

    public bool IsMuted { get; } = row.Paid is null;
}
