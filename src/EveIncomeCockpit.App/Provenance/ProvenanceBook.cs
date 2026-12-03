using System.Globalization;

using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Builds the lots (opening stock, market and contract purchases, confirmed drops) and the sales (market and
/// paid contracts) of all own characters and runs FIFO over them. A market purchase costs its price plus its
/// share of the buy order's listing fee; other broker fees are running costs of the period, not part of any lot. Trades between own characters are neither purchases nor sales.
/// </summary>
public sealed class ProvenanceBook(ProvenanceSources sources)
{
    /// <param name="ownCharacterIds">All of the user's characters.</param>
    /// <param name="withDrops">Drop detection reads every scan, so only the origin page asks for it.</param>
    public ProvenanceLedger Load(IReadOnlySet<long> ownCharacterIds, bool withDrops = false)
    {
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        var transactions = sources.Scans.Transactions().Where(row => row.IsPersonal && !ownCharacterIds.Contains(row.ClientId)).ToList();
        var orders = sources.OrderArchive.All();
        var fills = OrderFills.Match(orders, transactions);
        var placed = OrderFills.PlacedAt(orders, fills);
        var listingFees = ListingFees.Split(
            sources.Wallet.Journal(DateTimeOffset.MinValue, DateTimeOffset.MaxValue), orders, fills, transactions, ExpectedBrokerRate());
        var marketSales = transactions.Where(row => !row.IsBuy).ToList();
        var contractViews = sources.Contracts.Load(ownCharacterIds).Views;
        var decisions = sources.DropDecisions.Decisions();

        var purchases = MarketPurchases(transactions, listingFees).Concat(ContractPurchases(contractViews)).ToList();
        var sales = marketSales.Select(MarketDisposal).Concat(ContractDisposals(contractViews)).ToList();
        var openingScans = sources.Scans.OpeningScans();
        var drops = decisions.Values.Where(decision => decision.Confirmed).Select(decision => DropLot(decision.Candidate));
        var lots = purchases.Concat(new OpeningLots(sources).Build(openingScans, transactions, placed)).Concat(drops).ToList();
        var fifo = FifoLedger.Allocate(lots, sales);
        var candidates = withDrops ? new DropFinder(sources).Find(openingScans, purchases, sales) : [];

        return new ProvenanceLedger(
            lots,
            fifo.Covers.ToDictionary(cover => cover.Disposal.SaleId, StringComparer.Ordinal),
            fifo.Remaining,
            marketSales,
            placed,
            listingFees,
            candidates.Where(candidate => !decisions.ContainsKey((candidate.TypeId, candidate.FirstSeen))).ToList());
    }

    // Known only at NPC stations whose owner was read, for characters with a fee basis.
    private Func<PlacedOrder, decimal?> ExpectedBrokerRate()
    {
        var bases = sources.FeeBasis.All();
        var owners = sources.FeeBasis.StationOwners();

        return order => bases.TryGetValue(order.CharacterId, out var basis) && owners.TryGetValue(order.LocationId, out var owner)
            ? basis.NpcBrokerRate(owner)
            : null;
    }

    // The listing fee share of the buy order is part of what the units cost.
    private static IEnumerable<Acquisition> MarketPurchases(IEnumerable<WalletTransaction> transactions, ListingFeeSplit listingFees)
    {
        return transactions.Where(row => row.IsBuy).Select(row => new Acquisition(
            "tx:" + row.TransactionId.ToString(CultureInfo.InvariantCulture), row.TypeId, row.Quantity,
            row.UnitPrice > 0m ? row.UnitPrice - listingFees.ShareOf(row) / row.Quantity : null,
            row.Date, LotOrigin.MarketPurchase));
    }

    private static Acquisition DropLot(DropCandidate drop)
    {
        var id = string.Create(CultureInfo.InvariantCulture, $"drop:{drop.TypeId}:{drop.FirstSeen.UtcTicks}");

        return new Acquisition(id, drop.TypeId, drop.Quantity, 0m, drop.FirstSeen, LotOrigin.Drop);
    }

    private static Disposal MarketDisposal(WalletTransaction sale)
    {
        return new Disposal(ProvenanceLedger.MarketSaleId(sale), sale.TypeId, sale.Quantity, sale.Date);
    }

    // A single-type purchase has a known unit cost; for mixed contracts the single prices are unknown.
    private static IEnumerable<Acquisition> ContractPurchases(IEnumerable<ContractView> views)
    {
        foreach (var view in views.Where(view => view.Purpose == ContractPurpose.Purchase && view.Items is not null
            && view.Contract.Status is ContractStatus.Finished or ContractStatus.FinishedContractor or ContractStatus.FinishedIssuer))
        {
            var offered = view.Items!.Where(item => item.IsIncluded).ToList();
            var singleType = offered.Select(item => item.TypeId).Distinct().Count() == 1;
            var unitCost = singleType ? view.Contract.Price / offered.Sum(item => item.Quantity) : null;
            var at = view.Contract.DateCompleted ?? view.Contract.DateIssued;

            foreach (var item in offered)
            {
                yield return new Acquisition(ContractSourceId(view, item), item.TypeId, item.Quantity, unitCost, at, LotOrigin.ContractPurchase);
            }
        }
    }

    private static IEnumerable<Disposal> ContractDisposals(IEnumerable<ContractView> views)
    {
        return views
            .Where(view => view.Purpose is ContractPurpose.Sale or ContractPurpose.Buyback && view.Items is not null && view.Payment?.Entry is not null)
            .SelectMany(view => view.Items!.Where(item => item.IsIncluded)
                .Select(item => new Disposal(ContractSourceId(view, item), item.TypeId, item.Quantity, view.Payment!.Entry!.Date)));
    }

    private static string ContractSourceId(ContractView view, ContractItem item)
    {
        return string.Create(CultureInfo.InvariantCulture, $"contract:{view.Contract.ContractId}:{item.RecordId}");
    }
}
