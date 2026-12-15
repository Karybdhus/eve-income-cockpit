namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// What an industry or store lot costs: the materials its job or purchase consumed (FIFO disposals by id) plus the
/// job's fees or the store's ISK. Unknown fees make the whole cost unknown. Materials that were not bought (opening
/// stock, own mining and other own production) cost nothing; a purchase without a price makes the cost unknown.
/// Drops cost nothing in industry; a store purchase values them at <see cref="DropUnitValues"/>, because a dropped
/// recipe item counts as loot income there (a drop without a value makes the cost unknown).
/// </summary>
public sealed record ProductionCost(IReadOnlyList<string> InputIds, decimal? Fees)
{
    /// <summary>The value per unit of dropped inputs by item type; null when drops cost nothing.</summary>
    public IReadOnlyDictionary<int, decimal>? DropUnitValues { get; init; }

    public decimal? Total(IReadOnlyDictionary<string, DisposalCover> coverById)
    {
        ArgumentNullException.ThrowIfNull(coverById);

        var total = Fees;

        foreach (var inputId in InputIds)
        {
            total += coverById.TryGetValue(inputId, out var cover) ? InputCost(cover) + DropCost(cover) : null;
        }

        return total;
    }

    private static decimal? InputCost(DisposalCover cover)
    {
        return cover.Uses
            .Where(use => use.Origin is LotOrigin.MarketPurchase or LotOrigin.ContractPurchase or LotOrigin.Industry or LotOrigin.LoyaltyStore)
            .Aggregate((decimal?)0m, (sum, use) => sum + use.Cost);
    }

    /// <summary>What the dropped units of a cover are worth; null when one has no value.</summary>
    public decimal? DropCost(DisposalCover cover)
    {
        ArgumentNullException.ThrowIfNull(cover);

        var dropped = cover.QuantityFrom(LotOrigin.Drop);

        if (DropUnitValues is null || dropped == 0)
        {
            return 0m;
        }

        return DropUnitValues.TryGetValue(cover.Disposal.TypeId, out var value) ? value * dropped : null;
    }
}
