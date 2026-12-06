namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// What an industry lot costs: the materials its job consumed (FIFO disposals by id) plus the job's fees. Unknown
/// fees make the whole cost unknown. Materials that were not bought (opening stock, drops, own mining and other own
/// production) cost nothing; a purchase without a price makes the cost unknown.
/// </summary>
public sealed record ProductionCost(IReadOnlyList<string> InputIds, decimal? Fees)
{
    public decimal? Total(IReadOnlyDictionary<string, DisposalCover> coverById)
    {
        ArgumentNullException.ThrowIfNull(coverById);

        var total = Fees;

        foreach (var inputId in InputIds)
        {
            total += coverById.TryGetValue(inputId, out var cover) ? InputCost(cover) : null;
        }

        return total;
    }

    private static decimal? InputCost(DisposalCover cover)
    {
        return cover.Uses
            .Where(use => use.Origin is LotOrigin.MarketPurchase or LotOrigin.ContractPurchase or LotOrigin.Industry)
            .Aggregate((decimal?)0m, (sum, use) => sum + use.Cost);
    }
}
