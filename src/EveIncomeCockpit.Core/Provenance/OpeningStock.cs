namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Turns a character's first scan into opening stock as of the start of the cockpit's history. Everything owned
/// then without a proven purchase is opening stock, so no origin stays unknown and nobody has to click
/// through old items. Units sold in the history before the scan were owned at its start too; units bought
/// there keep their own purchase lots. Opening = scanned − bought + sold before the scan, never below 0. Earned goods
/// sold before the scan beyond what was bought were gained in that time (loot handed to the seller, ciphers turned into
/// site loot), so they do not raise the opening stock; those sales have no lot and count by their item kind.
/// </summary>
public static class OpeningStock
{
    /// <param name="characterId">The scanned character.</param>
    /// <param name="historyStart">When the stored history begins; opening lots date from just before it.</param>
    /// <param name="quantities">The first scan, by item type.</param>
    /// <param name="netBoughtBeforeScan">Units bought minus units sold by this character before the scan.</param>
    /// <param name="unitValues">The frozen opening value per unit; a type without one has an unknown cost.</param>
    public static IReadOnlyList<Acquisition> Lots(
        string characterId,
        DateTimeOffset historyStart,
        IReadOnlyDictionary<int, long> quantities,
        IReadOnlyDictionary<int, long> netBoughtBeforeScan,
        IReadOnlyDictionary<int, decimal> unitValues)
    {
        ArgumentNullException.ThrowIfNull(quantities);
        ArgumentNullException.ThrowIfNull(netBoughtBeforeScan);
        ArgumentNullException.ThrowIfNull(unitValues);

        return quantities.Keys
            .Union(netBoughtBeforeScan.Keys)
            .Select(typeId => (TypeId: typeId, Opening: quantities.GetValueOrDefault(typeId) - netBoughtBeforeScan.GetValueOrDefault(typeId)))
            .Where(entry => entry.Opening > 0)
            .Select(entry => new Acquisition(
                $"opening:{characterId}:{entry.TypeId}", entry.TypeId, entry.Opening,
                unitValues.TryGetValue(entry.TypeId, out var value) ? value : null, historyStart, LotOrigin.OpeningStock))
            .ToList();
    }

    /// <summary>Drops the sold-beyond-bought part of earned goods from the net purchases before the scan.</summary>
    public static IReadOnlyDictionary<int, long> WithoutEarnedSales(IReadOnlyDictionary<int, long> netBoughtBeforeScan, Func<int, bool> isEarned)
    {
        ArgumentNullException.ThrowIfNull(netBoughtBeforeScan);
        ArgumentNullException.ThrowIfNull(isEarned);

        return netBoughtBeforeScan.ToDictionary(pair => pair.Key, pair => pair.Value < 0 && isEarned(pair.Key) ? 0 : pair.Value);
    }
}
