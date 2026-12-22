using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// One market sale with what it earned: revenue minus its linked sales tax and its share of the sell order's
/// listing fee (<see cref="ListingFees"/>), minus the cost of the lots it used: the purchase price (with the buy
/// order's listing fee share), 0 for drops, own production and opening stock, whose estimated value is wealth, not
/// a price paid (real sale figures win over estimates), and the materials and fees of industry output. The
/// profit needs a known basis and the linked tax; without either it stays unknown, never a profit from a zero cost.
/// Only the purchased units are trading; the units of every other origin earn their own income with their own
/// share of tax and fees. Price changes and other broker fees are running costs of the period, not part of a sale.
/// </summary>
public sealed record TradeResult(WalletTransaction Sale, DisposalCover? Cover, decimal? Tax, decimal ListingFee = 0m)
{
    /// <summary>
    /// The seller is no trading character while traders are marked: the purchased units it sells are its own gear
    /// resold, their gain or loss is <see cref="ResaleProfit"/> and not trading.
    /// </summary>
    public bool IsResale { get; init; }

    public decimal Revenue => Sale.UnitPrice * Sale.Quantity;

    public SaleKind Kind => Cover is not { HasProfitBasis: true } cover ? SaleKind.UnknownBasis : ResaleOr(KindOf(cover));

    public decimal? Cost => Cover?.ProfitCost;

    public decimal? Profit => Cost is { } cost && Tax is { } tax ? Revenue + tax + ListingFee - cost : null;

    /// <summary>Opening stock units' share of the revenue after tax and fees: its own income, not trading.</summary>
    public decimal? ProfitFromOpeningStock => NetPart(Cover?.QuantityFrom(LotOrigin.OpeningStock));

    /// <summary>Drop units' share of the revenue after tax and fees: loot.</summary>
    public decimal? DropProceeds => NetPart(Cover?.QuantityFrom(LotOrigin.Drop));

    /// <summary>Industry units' share of the revenue after tax and fees, minus their production cost: industry profit.</summary>
    public decimal? IndustryProfit => NetPart(Cover?.QuantityFrom(LotOrigin.Industry)) - Cover?.CostFrom(LotOrigin.Industry);

    /// <summary>Store units' share of the revenue after tax and fees, minus their store ISK and recipe cost: LP store profit.</summary>
    public decimal? StoreProfit => NetPart(Cover?.QuantityFrom(LotOrigin.LoyaltyStore)) - Cover?.CostFrom(LotOrigin.LoyaltyStore);

    /// <summary>Own production (uncovered units and mined ore) share of the revenue after tax and fees: income by item type.</summary>
    public decimal? ProductionProceeds => NetPart(Cover?.Uncovered + Cover?.QuantityFrom(LotOrigin.Mining));

    /// <summary>What trading itself earned: the profit of the purchased units; null while the profit is unknown.</summary>
    public decimal? TradeProfit => IsResale ? Profit * 0m : PurchasedProfit;

    /// <summary>What a character outside trading gained or lost reselling its own purchases; null while the profit is unknown.</summary>
    public decimal? ResaleProfit => IsResale ? PurchasedProfit : Profit * 0m;

    /// <summary>The revenue of the purchased units.</summary>
    public decimal TradeRevenue => TradePart(Revenue);

    /// <summary>The traded units' share of an amount of this sale; all of it while the cover is unknown, none for a resale.</summary>
    public decimal TradePart(decimal amount) => IsResale ? 0m : Cover is null || Sale.Quantity == 0 ? amount : amount * Cover.PurchasedQuantity / Sale.Quantity;

    private decimal? PurchasedProfit => Profit - ProfitFromOpeningStock - DropProceeds - ProductionProceeds - IndustryProfit - StoreProfit;

    private SaleKind ResaleOr(SaleKind kind) => IsResale && kind == SaleKind.Trade ? SaleKind.Resale : kind;

    private decimal? NetPart(long? units)
    {
        return Profit is null || units is not { } count || Sale.Quantity == 0 ? null : (Revenue + Tax!.Value + ListingFee) * count / Sale.Quantity;
    }

    private static SaleKind KindOf(DisposalCover cover)
    {
        var origins = cover.Uses.Select(use => use.Origin is LotOrigin.ContractPurchase ? LotOrigin.MarketPurchase : use.Origin).Distinct().ToList();

        return (origins, cover.Uncovered > 0) switch
        {
            ([], true) or ([LotOrigin.Mining], _) => SaleKind.OwnProduction,
            ([LotOrigin.OpeningStock], false) => SaleKind.OpeningStock,
            ([LotOrigin.Drop], false) => SaleKind.Drop,
            ([LotOrigin.Industry], false) => SaleKind.Industry,
            ([LotOrigin.LoyaltyStore], false) => SaleKind.LoyaltyStore,
            ([LotOrigin.MarketPurchase], false) => SaleKind.Trade,
            _ => SaleKind.Mixed,
        };
    }
}
