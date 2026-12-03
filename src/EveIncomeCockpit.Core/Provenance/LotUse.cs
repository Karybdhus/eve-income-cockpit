namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// The part of a lot a sale used up.
/// </summary>
public sealed record LotUse(string SourceId, LotOrigin Origin, long Quantity, decimal? UnitCost)
{
    public decimal? Cost => UnitCost * Quantity;
}
