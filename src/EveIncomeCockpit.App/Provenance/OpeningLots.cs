using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Builds the opening stock of all characters as one whole, as of the start of the stored history. Units bought before the
/// first scan, on the market or through a contract, keep their own lots; units sold before it were owned at the
/// start, unless they are earned goods such as ore or salvage, which were gained in that time. Items listed in sell orders at the first scan were owned too, although no asset scan shows them: units
/// still listed on orders first placed before the scan, and units those orders sold after it, count as owned at
/// the scan. Each opening type is valued once and frozen; types without a value yet get today's price the first
/// time they appear.
/// </summary>
public sealed class OpeningLots(ProvenanceSources sources)
{
    private const string Account = "account";

    public IReadOnlyList<Acquisition> Build(IReadOnlyList<CharacterQuantities> openingScans, OpeningEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(openingScans);
        ArgumentNullException.ThrowIfNull(evidence);

        var historyStart = HistoryStart(openingScans, evidence);
        var owned = OwnedAtOpening(openingScans, evidence);
        var types = sources.Assets.Types.All();
        var netBought = OpeningStock.WithoutEarnedSales(
            SumByType(openingScans.Select(scan => NetBoughtBeforeScan(scan, OwnerOf(scan), evidence))),
            typeId => EarnedGoods.IsEarned(types.GetValueOrDefault(typeId)));
        var raw = OpeningStock.Lots(Account, historyStart, owned, netBought, new Dictionary<int, decimal>());
        var values = FrozenValues(raw.Select(lot => lot.TypeId).ToHashSet());

        return OpeningStock.ByHolder(OpeningStock.Lots(Account, historyStart, owned, netBought, values), Shares(openingScans, evidence));
    }

    // Who held the opening units: held at the scan less bought before it plus sold before it, per character.
    private Dictionary<long, IReadOnlyDictionary<int, long>> Shares(IReadOnlyList<CharacterQuantities> openingScans, OpeningEvidence evidence)
    {
        return openingScans.ToDictionary(
            OwnerOf,
            scan =>
            {
                var owner = OwnerOf(scan);
                var held = WithListedUnits(scan, owner, evidence);
                var bought = NetBoughtBeforeScan(scan, owner, evidence);

                return (IReadOnlyDictionary<int, long>)held.Keys.Union(bought.Keys)
                    .ToDictionary(typeId => typeId, typeId => held.GetValueOrDefault(typeId) - bought.GetValueOrDefault(typeId));
            });
    }

    /// <summary>What all characters held at their first scans, units listed in sell orders included.</summary>
    public Dictionary<int, long> OwnedAtOpening(IReadOnlyList<CharacterQuantities> openingScans, OpeningEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(openingScans);
        ArgumentNullException.ThrowIfNull(evidence);

        return SumByType(openingScans.Select(scan => WithListedUnits(scan, OwnerOf(scan), evidence)));
    }

    // Opening lots predate every stored sale, so FIFO lets a sale before the first scan use them.
    private static DateTimeOffset HistoryStart(IReadOnlyList<CharacterQuantities> scans, OpeningEvidence evidence)
    {
        var earliest = evidence.Transactions.Select(row => row.Date)
            .Concat(evidence.ContractFlows.Select(flow => flow.At))
            .Concat(evidence.MinedFlows.Select(flow => flow.At))
            .Concat(evidence.ProducedFlows.Select(flow => flow.At))
            .Concat(scans.Select(scan => scan.At))
            .DefaultIfEmpty(DateTimeOffset.UnixEpoch)
            .Min();

        return earliest.AddSeconds(-1);
    }

    private static long OwnerOf(CharacterQuantities scan)
    {
        return long.Parse(scan.CharacterId, CultureInfo.InvariantCulture);
    }

    // Goods move between own characters without any record (a contract to an alt, a trade window): one character's
    // purchase then shows up in another one's scan or sale. Only the account as a whole balances, so characters are
    // summed before the opening quantity is clamped at zero.
    private static Dictionary<int, long> SumByType(IEnumerable<Dictionary<int, long>> perCharacter)
    {
        var total = new Dictionary<int, long>();

        foreach (var (typeId, quantity) in perCharacter.SelectMany(quantities => quantities))
        {
            total[typeId] = total.GetValueOrDefault(typeId) + quantity;
        }

        return total;
    }

    private static Dictionary<int, long> NetBoughtBeforeScan(CharacterQuantities scan, long owner, OpeningEvidence evidence)
    {
        var market = evidence.Transactions
            .Where(row => row.OwnerCharacterId == owner && row.Date < scan.At)
            .Select(row => (row.TypeId, Quantity: row.IsBuy ? (long)row.Quantity : -row.Quantity));
        var contracts = evidence.ContractFlows
            .Where(flow => flow.CharacterId == owner && flow.At < scan.At)
            .Select(flow => (flow.TypeId, flow.Quantity));
        var produced = evidence.MinedFlows.Concat(evidence.ProducedFlows)
            .Where(flow => flow.CharacterId == owner && flow.At < scan.At)
            .Select(flow => (flow.TypeId, flow.Quantity));

        return market.Concat(contracts).Concat(produced)
            .GroupBy(flow => flow.TypeId)
            .ToDictionary(group => group.Key, group => group.Sum(flow => flow.Quantity));
    }

    private Dictionary<int, long> WithListedUnits(CharacterQuantities scan, long owner, OpeningEvidence evidence)
    {
        var owned = new Dictionary<int, long>(scan.ByType);

        void Add(int typeId, long quantity) => owned[typeId] = owned.GetValueOrDefault(typeId) + quantity;

        foreach (var sale in evidence.Transactions.Where(row => row.OwnerCharacterId == owner && !row.IsBuy && row.Date >= scan.At
            && evidence.OrderPlacedByTransaction.TryGetValue((row.OwnerCharacterId, row.TransactionId), out var placed) && placed < scan.At))
        {
            Add(sale.TypeId, sale.Quantity);
        }

        foreach (var order in sources.Assets.Orders.Current(scan.CharacterId)?.Orders.Where(order => !order.IsBuyOrder) ?? [])
        {
            // The current issue time is the last price change; the archive knows when the order was listed.
            var archived = evidence.OrderFirstPlaced.GetValueOrDefault((owner, order.OrderId), order.Issued);
            var firstPlaced = archived < order.Issued ? archived : order.Issued;

            if (firstPlaced < scan.At)
            {
                Add(order.TypeId, order.VolumeRemain);
            }
        }

        foreach (var ((_, typeId), units) in evidence.ListedOnClosedOrders.Where(entry => entry.Key.Owner == owner))
        {
            Add(typeId, units);
        }

        return owned;
    }



    private IReadOnlyDictionary<int, decimal> FrozenValues(IReadOnlySet<int> typeIds)
    {
        var frozen = sources.Valuations.Values();
        var missing = typeIds.Where(typeId => !frozen.ContainsKey(typeId)).ToList();

        if (missing.Count == 0)
        {
            return frozen;
        }

        var prices = sources.Assets.Prices.Book();
        sources.Valuations.Freeze(missing.Select(prices.Find).OfType<UnitPrice>(), sources.Clock.GetUtcNow());

        return sources.Valuations.Values();
    }
}
