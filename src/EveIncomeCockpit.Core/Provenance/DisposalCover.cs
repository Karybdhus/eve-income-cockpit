namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Which lots a sale used up, oldest first, and how much of it no known lot covers.
/// </summary>
public sealed record DisposalCover(Disposal Disposal, IReadOnlyList<LotUse> Uses, long Uncovered)
{
    /// <summary>
    /// Every unit came from a lot whose cost counts against a sale. Opening stock has no purchase price: its
    /// estimated value is wealth, not a cost, so it counts as 0 and the sale earns its real price.
    /// </summary>
    public bool HasProfitBasis => Uncovered == 0 && Uses.All(use => use.Origin == LotOrigin.OpeningStock || use.UnitCost is not null);

    /// <summary>The cost a sale is charged with: purchase prices and drops at 0, opening stock at 0.</summary>
    public decimal? ProfitCost => HasProfitBasis ? Uses.Where(use => use.Origin != LotOrigin.OpeningStock).Sum(use => use.Cost!.Value) : null;

    public long QuantityFrom(LotOrigin origin)
    {
        return Uses.Where(use => use.Origin == origin).Sum(use => use.Quantity);
    }

    public decimal? CostFrom(LotOrigin origin)
    {
        var uses = Uses.Where(use => use.Origin == origin).ToList();

        return uses.All(use => use.UnitCost is not null) ? uses.Sum(use => use.Cost!.Value) : null;
    }
}
