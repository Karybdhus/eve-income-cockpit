using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// One market sale with what it earned: revenue minus its linked sales tax, minus the cost of the lots it
/// used: the purchase price, 0 for a drop, and 0 for opening stock, whose estimated value is wealth, not a
/// price paid (real sale figures win over estimates; manufacturing costs come with the industry module). The
/// profit needs a known basis and the linked tax; without either it stays unknown, never a profit from a zero cost. Broker fees are not part of a sale:
/// they are running costs of the period.
/// </summary>
public sealed record TradeResult(WalletTransaction Sale, DisposalCover? Cover, decimal? Tax)
{
    public decimal Revenue => Sale.UnitPrice * Sale.Quantity;

    public SaleKind Kind => Cover is not { HasProfitBasis: true } cover ? SaleKind.UnknownBasis : KindOf(cover);

    public decimal? Cost => Cover?.ProfitCost;

    public decimal? Profit => Cost is { } cost && Tax is { } tax ? Revenue + tax - cost : null;

    /// <summary>
    /// The part of the profit that came from opening stock without a known purchase price: its units' share of the
    /// revenue after tax. Shown separately, so old stock does not hide how the actual trading went.
    /// </summary>
    public decimal? ProfitFromOpeningStock => Profit is null || Cover is null || Sale.Quantity == 0
        ? null
        : (Revenue + Tax!.Value) * Cover.QuantityFrom(LotOrigin.OpeningStock) / Sale.Quantity;

    private static SaleKind KindOf(DisposalCover cover)
    {
        var origins = cover.Uses.Select(use => use.Origin).Distinct().ToList();

        return origins switch
        {
            [LotOrigin.OpeningStock] => SaleKind.OpeningStock,
            [LotOrigin.Drop] => SaleKind.Drop,
            _ when origins.TrueForAll(origin => origin is LotOrigin.MarketPurchase or LotOrigin.ContractPurchase) => SaleKind.Trade,
            _ => SaleKind.Mixed,
        };
    }
}
