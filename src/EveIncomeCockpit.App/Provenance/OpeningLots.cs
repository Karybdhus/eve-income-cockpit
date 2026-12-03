using System.Globalization;

using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Builds the opening stock of every character as of the start of the stored history. Items listed in sell
/// orders at the first scan were owned too, although no asset scan shows them: units still listed on orders
/// placed before the scan, and units those orders sold after it, count as owned at the scan. Each opening
/// type is valued once and frozen; types without a value yet get today's price the first time they appear.
/// </summary>
public sealed class OpeningLots(ProvenanceSources sources)
{
    public IReadOnlyList<Acquisition> Build(IReadOnlyList<CharacterQuantities> openingScans, IReadOnlyList<WalletTransaction> transactions, IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> placedOrders)
    {
        ArgumentNullException.ThrowIfNull(openingScans);
        ArgumentNullException.ThrowIfNull(transactions);
        ArgumentNullException.ThrowIfNull(placedOrders);

        var historyStart = HistoryStart(openingScans, transactions);
        var raw = openingScans.SelectMany(scan => LotsOf(scan, transactions, placedOrders, historyStart, new Dictionary<int, decimal>())).ToList();
        var values = FrozenValues(raw.Select(lot => lot.TypeId).ToHashSet());

        return openingScans.SelectMany(scan => LotsOf(scan, transactions, placedOrders, historyStart, values)).ToList();
    }

    // Opening lots predate every stored sale, so FIFO lets a sale before the first scan use them.
    private static DateTimeOffset HistoryStart(IReadOnlyList<CharacterQuantities> scans, IReadOnlyList<WalletTransaction> transactions)
    {
        var earliest = transactions.Select(row => row.Date).Concat(scans.Select(scan => scan.At)).DefaultIfEmpty(DateTimeOffset.UnixEpoch).Min();

        return earliest.AddSeconds(-1);
    }

    private IReadOnlyList<Acquisition> LotsOf(
        CharacterQuantities scan, IReadOnlyList<WalletTransaction> transactions, IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> placedOrders, DateTimeOffset historyStart, IReadOnlyDictionary<int, decimal> values)
    {
        var owner = long.Parse(scan.CharacterId, CultureInfo.InvariantCulture);
        var own = transactions.Where(row => row.OwnerCharacterId == owner).ToList();
        var netBought = own
            .Where(row => row.Date < scan.At)
            .GroupBy(row => row.TypeId)
            .ToDictionary(group => group.Key, group => group.Sum(row => row.IsBuy ? (long)row.Quantity : -row.Quantity));

        return OpeningStock.Lots(scan.CharacterId, historyStart, WithListedUnits(scan, own, placedOrders), netBought, values);
    }

    private Dictionary<int, long> WithListedUnits(CharacterQuantities scan, List<WalletTransaction> own, IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> placedOrders)
    {
        var owned = new Dictionary<int, long>(scan.ByType);

        void Add(int typeId, long quantity) => owned[typeId] = owned.GetValueOrDefault(typeId) + quantity;

        foreach (var sale in own.Where(row => !row.IsBuy && row.Date >= scan.At
            && placedOrders.TryGetValue((row.OwnerCharacterId, row.TransactionId), out var placed) && placed < scan.At))
        {
            Add(sale.TypeId, sale.Quantity);
        }

        foreach (var order in sources.Assets.Orders.Current(scan.CharacterId)?.Orders.Where(order => !order.IsBuyOrder && order.Issued < scan.At) ?? [])
        {
            Add(order.TypeId, order.VolumeRemain);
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
        sources.Valuations.Freeze(missing.Select(prices.Find).OfType<Core.Assets.UnitPrice>(), sources.Clock.GetUtcNow());

        return sources.Valuations.Values();
    }
}
