namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// The lowest asking price per blueprint original and research level from public contracts (user, 2026-12-10).
/// Only an open sell contract that holds exactly one blueprint original and asks nothing in return counts: a bundle
/// cannot be split into a price per item. The lowest ask is the active price, like the only side of a Jita book.
/// </summary>
public static class BlueprintOffers
{
    public static IReadOnlyDictionary<BlueprintResearch, decimal> Lowest(
        IEnumerable<PublicContract> contracts,
        IEnumerable<PublicContractItem> items,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(contracts);
        ArgumentNullException.ThrowIfNull(items);

        var open = contracts
            .Where(contract => contract.IsItemExchange && contract.Price > 0m && contract.ExpiresAt > now)
            .ToDictionary(contract => contract.ContractId, contract => contract.Price);
        var lowest = new Dictionary<BlueprintResearch, decimal>();

        foreach (var group in items.Where(item => open.ContainsKey(item.ContractId)).GroupBy(item => item.ContractId))
        {
            if (SingleOriginal(group.ToList()) is not { } research)
            {
                continue;
            }

            var price = open[group.Key];

            if (!lowest.TryGetValue(research, out var known) || price < known)
            {
                lowest[research] = price;
            }
        }

        return lowest;
    }

    private static BlueprintResearch? SingleOriginal(List<PublicContractItem> lines)
    {
        if (lines is not [{ IsIncluded: true, IsBlueprintCopy: false, Quantity: 1, MaterialEfficiency: { } me, TimeEfficiency: { } te } line])
        {
            return null;
        }

        return new BlueprintResearch(line.TypeId, me, te);
    }
}
