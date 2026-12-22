namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// A trader's stock moves through sell orders the asset scans cannot see: listed units vanish and come back when an
/// order is cancelled or expires. So a rise of a type the traders already had a market order or transaction for is
/// no evidence of a gift; only rises before the first market activity of their type count.
/// </summary>
public static class UntradedGoods
{
    public static IReadOnlyList<DropCandidate> Keep(IEnumerable<DropCandidate> rises, IReadOnlyDictionary<int, DateTimeOffset> firstMarketActivity)
    {
        ArgumentNullException.ThrowIfNull(rises);
        ArgumentNullException.ThrowIfNull(firstMarketActivity);

        return rises.Where(rise => !firstMarketActivity.TryGetValue(rise.TypeId, out var first) || first > rise.FirstSeen).ToList();
    }
}
