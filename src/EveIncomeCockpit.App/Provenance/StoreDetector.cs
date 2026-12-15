using System.Globalization;

using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Reads what store purchase detection needs: the <c>lp_store</c> journal entries of the own characters, the point
/// snapshots, the stored offers and, for the offer types that could fit, each character's asset quantities per scan.
/// </summary>
public sealed class StoreDetector(ProvenanceSources sources, LoyaltyStores loyalty)
{
    // The asset and point reads of one sync run lie a few minutes apart; a scan up to this long after a snapshot still
    // belongs to it. Without a scan in that window the next scan after the purchase tells whether the item came.
    private static readonly TimeSpan SyncSpread = TimeSpan.FromMinutes(15);

    public StoreDetection Detect(IReadOnlySet<long> ownCharacterIds)
    {
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        var payments = sources.Wallet.Journal(DateTimeOffset.MinValue, DateTimeOffset.MaxValue)
            .Where(entry => entry.RefType == "lp_store" && entry.Amount < 0m && ownCharacterIds.Contains(entry.OwnerCharacterId))
            .Select(entry => new StorePayment(entry.OwnerCharacterId, entry.Id, entry.Date, entry.Amount!.Value))
            .ToList();
        var snapshots = loyalty.Balances.All().Where(snapshot => ownCharacterIds.Contains(snapshot.CharacterId)).ToList();
        var catalog = loyalty.Offers.Catalog();

        if (snapshots.Count == 0 && payments.Count == 0)
        {
            return StoreDetection.None;
        }

        var series = sources.Scans.TrackedQuantities(CandidateTypes(payments, snapshots, catalog));

        return StorePurchaseDetection.Find(payments, snapshots, catalog, RiseIn(series));
    }

    // Only offer types a payment or a free offer could explain are read from the scans.
    private static HashSet<int> CandidateTypes(List<StorePayment> payments, List<LoyaltySnapshot> snapshots, OfferCatalog catalog)
    {
        var amounts = payments.Select(payment => -payment.Amount).ToHashSet();
        var corporations = snapshots.SelectMany(snapshot => snapshot.PointsByCorporation.Keys).ToHashSet();

        return catalog.Corporations
            .Where(corporations.Contains)
            .SelectMany(corporationId => catalog.Sets(corporationId))
            .SelectMany(set => set.Offers)
            .Where(offer => offer.IskCost == 0m || amounts.Any(amount => amount % offer.IskCost == 0m))
            .Select(offer => offer.TypeId)
            .ToHashSet();
    }

    private static ItemRise RiseIn(IReadOnlyList<CharacterQuantities> series)
    {
        var byCharacter = series
            .GroupBy(measurement => long.Parse(measurement.CharacterId, CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.OrderBy(measurement => measurement.At).ToList());

        return (characterId, typeId, after, until) =>
        {
            if (!byCharacter.TryGetValue(characterId, out var measurements))
            {
                return 0;
            }

            var before = measurements.LastOrDefault(measurement => measurement.At <= after);
            var later = measurements.LastOrDefault(measurement => measurement.At > after && measurement.At <= until + SyncSpread)
                ?? measurements.FirstOrDefault(measurement => measurement.At > after);

            return before is null || later is null ? 0 : Math.Max(0, later.ByType.GetValueOrDefault(typeId) - before.ByType.GetValueOrDefault(typeId));
        };
    }
}
