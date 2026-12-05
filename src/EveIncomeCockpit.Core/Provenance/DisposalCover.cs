namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Which lots a sale used up, oldest first, and how much of it no lot covers. Uncovered units came in after the
/// history started without any receipt: own production (mined, harvested, looted), which cost nothing.
/// </summary>
public sealed record DisposalCover(Disposal Disposal, IReadOnlyList<LotUse> Uses, long Uncovered)
{
    /// <summary>
    /// Every unit has a known cost against the sale. Opening stock has no purchase price: its estimated value is
    /// wealth, not a cost, so it counts as 0 like drops and own production. Only a purchase without a unit price
    /// (a mixed contract) leaves the cost unknown.
    /// </summary>
    public bool HasProfitBasis => Uses.All(use => use.Origin == LotOrigin.OpeningStock || use.UnitCost is not null);

    /// <summary>The cost a sale is charged with: purchase prices; drops, opening stock and own production at 0.</summary>
    public decimal? ProfitCost => HasProfitBasis ? Uses.Where(use => use.Origin != LotOrigin.OpeningStock).Sum(use => use.Cost!.Value) : null;

    public long QuantityFrom(LotOrigin origin)
    {
        return Uses.Where(use => use.Origin == origin).Sum(use => use.Quantity);
    }

    /// <summary>Units bought on the market or by contract.</summary>
    public long PurchasedQuantity => QuantityFrom(LotOrigin.MarketPurchase) + QuantityFrom(LotOrigin.ContractPurchase);

    public decimal? CostFrom(LotOrigin origin)
    {
        var uses = Uses.Where(use => use.Origin == origin).ToList();

        return uses.All(use => use.UnitCost is not null) ? uses.Sum(use => use.Cost!.Value) : null;
    }
}
