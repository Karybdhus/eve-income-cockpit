using System.Globalization;

using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Units in a sell order at a character's first scan that is closed by now: the scan does not show them, and the
/// opening stock only knows orders still open. When the order closed is unknown, and before the scan its units went
/// back to the hangar and into the scan. So the proof is the character's next sell order of the type after the scan:
/// what it listed beyond the last scan before it and the purchases since came out of the closed order, up to the
/// units that order never sold.
/// </summary>
public sealed class ListingsAtOpening(ProvenanceSourceStore scans)
{
    public IReadOnlyDictionary<(long Owner, int TypeId), long> Of(
        IReadOnlyList<CharacterQuantities> openingScans, IReadOnlyList<PlacedOrder> versions, IReadOnlyList<ClosedListing> closed, IReadOnlyList<WalletTransaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(openingScans);
        ArgumentNullException.ThrowIfNull(versions);
        ArgumentNullException.ThrowIfNull(closed);
        ArgumentNullException.ThrowIfNull(transactions);

        var openingAt = openingScans.ToDictionary(scan => long.Parse(scan.CharacterId, CultureInfo.InvariantCulture), scan => scan.At);
        var unsold = closed
            .Where(listing => openingAt.TryGetValue(listing.CharacterId, out var at) && listing.FirstPlaced < at)
            .GroupBy(listing => (listing.CharacterId, listing.TypeId))
            .ToDictionary(group => group.Key, group => group.Sum(listing => listing.Unsold));
        var series = scans.TrackedQuantities(unsold.Keys.Select(key => key.TypeId).Distinct().ToList());
        var listed = new Dictionary<(long, int), long>();

        foreach (var ((owner, typeId), units) in unsold)
        {
            if (NextListing(versions, owner, typeId, openingAt[owner]) is not { } next)
            {
                continue;
            }

            var before = series.Where(entry => entry.CharacterId == owner.ToString(CultureInfo.InvariantCulture) && entry.At <= next.Placed).MaxBy(entry => entry.At);
            var held = before?.ByType.GetValueOrDefault(typeId) ?? 0;
            var bought = transactions
                .Where(row => row.OwnerCharacterId == owner && row.TypeId == typeId && row.IsBuy && row.Date > (before?.At ?? DateTimeOffset.MinValue) && row.Date <= next.Placed)
                .Sum(row => (long)row.Quantity);
            var fromClosed = Math.Clamp(next.Volume - held - bought, 0, units);

            if (fromClosed > 0)
            {
                listed[(owner, typeId)] = fromClosed;
            }
        }

        return listed;
    }

    private static (DateTimeOffset Placed, long Volume)? NextListing(IReadOnlyList<PlacedOrder> versions, long owner, int typeId, DateTimeOffset openingAt)
    {
        return versions
            .Where(version => version.CharacterId == owner && version.TypeId == typeId && !version.IsBuy)
            .GroupBy(version => version.OrderId)
            .Select(order => (Placed: order.Min(version => version.Issued), Volume: order.Max(version => version.VolumeTotal)))
            .Where(order => order.Placed > openingAt)
            .OrderBy(order => order.Placed)
            .Cast<(DateTimeOffset, long)?>()
            .FirstOrDefault();
    }
}
