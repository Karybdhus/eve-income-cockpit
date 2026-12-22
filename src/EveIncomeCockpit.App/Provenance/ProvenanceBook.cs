using System.Globalization;

using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Mining;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Provenance;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Builds the lots (opening stock, market and contract purchases, confirmed drops, industry output) and the sales
/// (market and paid contracts, materials consumed by jobs), with mined ore as lots of its own, of all own characters and runs FIFO over them. A market purchase costs its price plus its
/// share of the buy order's listing fee; other broker fees are running costs of the period, not part of any lot. Trades between own characters are neither purchases nor sales.
/// </summary>
public sealed class ProvenanceBook(ProvenanceSources sources, DataVersion? version = null)
{
    private readonly VersionedCache<ProvenanceLedger> _cache = new(version);

    /// <summary>The ledger is rebuilt from the whole history, so a result is kept until the database changes.</summary>
    /// <param name="ownCharacterIds">All of the user's characters.</param>
    public ProvenanceLedger Load(IReadOnlySet<long> ownCharacterIds)
    {
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        return _cache.Get(ownCharacterIds, () => Build(ownCharacterIds));
    }

    private ProvenanceLedger Build(IReadOnlySet<long> ownCharacterIds)
    {
        var transactions = sources.Scans.Transactions().Where(row => row.IsPersonal && !ownCharacterIds.Contains(row.ClientId)).ToList();
        var orders = sources.OrderArchive.All();
        var journal = sources.Wallet.Journal(DateTimeOffset.MinValue, DateTimeOffset.MaxValue);
        var fills = OrderFills.Match(orders, transactions, InstantPurchases.Of(journal), sources.OrderReadings.All());
        var firstPlaced = OrderFills.FirstPlaced(orders);
        var placed = OrderFills.PlacedAt(firstPlaced, fills);
        var listingFees = ListingFees.Split(journal, orders, fills, transactions, ExpectedBrokerRate());
        var marketSales = transactions.Where(row => !row.IsBuy).ToList();
        var contractViews = sources.Contracts.Load(ownCharacterIds).Views;
        var decisions = sources.DropDecisions.Decisions();
        var pools = new LotPools(sources.Traders.All());

        var purchases = MarketPurchases(transactions, listingFees, pools).Concat(ContractPurchases(contractViews, pools)).ToList();
        var typeOf = sources.Assets.Types.All();
        var planetaryLots = new PlanetaryLots(typeId => PlanetaryGoods.Is(typeOf.GetValueOrDefault(typeId)));
        var planetary = purchases.Where(planetaryLots.Holds).ToList();
        var sales = marketSales.Select(sale => MarketDisposal(sale, pools)).Concat(ContractDisposals(contractViews, pools)).ToList();
        var openingScans = sources.Scans.OpeningScans();
        var mined = sources.Mining?.All() ?? [];
        var industry = planetaryLots.ForJobs(sources.Industry?.Build(pools, purchases) ?? IndustrySteps.None);
        var store = Store(ownCharacterIds, pools);
        var evidence = new OpeningEvidence(transactions, placed, firstPlaced, ContractGoods.Flows(contractViews))
        {
            MinedFlows = mined.Select(entry => new CharacterItemFlow(entry.CharacterId, entry.TypeId, entry.Quantity, entry.DayStart)).ToList(),
            ProducedFlows = [.. ProducedFlows(industry), .. StoreFlows(store)],
            ListedOnClosedOrders = new ListingsAtOpening(sources.Scans).Of(openingScans, orders, ClosedListings.Of(orders, transactions, fills, OpenOrders(ownCharacterIds)), transactions),
        };
        // Recipe items of store purchases (insignias, tags) are watched too, so a dropped one becomes a drop lot.
        var watched = typeOf.Values.Where(DropTracking.IsTracked).Select(type => type.TypeId).Union(store.Consumption.Select(input => input.TypeId)).ToHashSet();
        var planetaryTypes = typeOf.Values.Where(PlanetaryGoods.Is).Select(type => type.TypeId).ToHashSet();
        var levels = new AccountLevels(sources).Levels(
            watched.Union(planetaryTypes).ToList(), openingScans, [.. purchases, .. industry.Outputs, .. store.Lots], [.. sales, .. industry.Consumption, .. store.Consumption], evidence);
        var directTrades = new DirectTrades(sources.Scans, journal, ownCharacterIds);
        var transfers = planetaryLots.ForTransfers([.. Transfers(contractViews, pools), .. DirectTrades.Transfers(directTrades.Moves(), pools)]).ToList();
        var mining = MiningLots.Of(mined, pools).ToList();
        var detected = AccountLevels.Find(levels.Where(level => watched.Contains(level.TypeId)));
        var tradingDetected = TradingDrops(
            watched.Union(planetaryTypes).ToHashSet(), FirstMarketActivity(orders, transactions), pools, [.. purchases, .. industry.Outputs, .. store.Lots, .. mining], [.. sales, .. industry.Consumption, .. store.Consumption], transfers, openingScans, evidence);
        var priceBook = sources.Assets.Prices.Book();
        var dropLots = new DropLots(decisions, sources.DropDecisions.Prices(), directTrades.Payments(), typeId => priceBook.Find(typeId)?.Price);
        var drops = dropLots.Of(detected, LotPools.Shared, tradingDetected, TradingPool(pools));
        var opening = new OpeningLots(sources);
        // Bought planetary goods only feed jobs; their sold units count as own production.
        var lots = purchases.Except(planetary).Concat(planetary.Select(PlanetaryLots.Reserve)).Concat(opening.Build(openingScans, evidence)).Concat(drops).Concat(industry.Outputs)
            .Concat(mining).Concat(store.Lots).ToList();
        var fifo = new ConsumptionTracker(sources).Allocate(lots, [.. sales, .. industry.Consumption, .. store.Consumption], transfers, openingScans, opening.OwnedAtOpening(openingScans, evidence));
        var coverBySale = fifo.Covers.ToDictionary(cover => cover.Disposal.SaleId, StringComparer.Ordinal);

        // What is left of bought planetary goods is already a planetary cost, so it is no stock of the other areas.
        return new ProvenanceLedger(
            lots.Where(lot => !PlanetaryLots.IsReserved(lot)).ToList(),
            coverBySale,
            fifo.Remaining.Where(lot => !PlanetaryLots.IsReserved(lot)).ToList(),
            marketSales,
            placed,
            listingFees,
            AutoDrops.Rejected([.. detected, .. tradingDetected], decisions).OrderByDescending(drop => drop.FirstSeen).ToList())
        {
            Industry = industry,
            Store = StoreResults.Of(store, coverBySale),
            PlanetaryLevels = levels.Where(level => planetaryTypes.Contains(level.TypeId)).ToList(),
            PlanetaryPurchases = PlanetaryPurchases.Of(planetary, PlanetaryLots.UsedByJobs(coverBySale, industry), contractViews, sources.Assets.Prices.Book()),
        };
    }

    // Store purchases cost their dropped recipe items at today's valuation price, as loot income on the purchase day.
    private StoreSteps Store(IReadOnlySet<long> ownCharacterIds, LotPools pools)
    {
        if (sources.Loyalty is not { } loyalty)
        {
            return StoreSteps.None;
        }

        var detection = new StoreDetector(sources, loyalty).Detect(ownCharacterIds);
        var prices = sources.Assets.Prices.Book();
        var values = detection.Purchases
            .SelectMany(purchase => purchase.RequiredItems.Select(item => item.TypeId))
            .Distinct()
            .Select(typeId => (TypeId: typeId, Price: prices.Find(typeId)?.Price))
            .Where(entry => entry.Price is not null)
            .ToDictionary(entry => entry.TypeId, entry => entry.Price!.Value);

        return StoreSteps.Of(detection, pools, values);
    }

    private static IEnumerable<CharacterItemFlow> StoreFlows(StoreSteps store)
    {
        return store.Detection.Purchases.Select(purchase => new CharacterItemFlow(purchase.CharacterId, purchase.Offer.TypeId, purchase.Units, purchase.At));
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

    // The output sits with the character who delivered the job, so a sale of it before the first scan is no opening stock.
    private static List<CharacterItemFlow> ProducedFlows(IndustrySteps industry)
    {
        var deliveredBy = industry.Jobs.ToDictionary(
            job => "job:" + job.JobId.ToString(CultureInfo.InvariantCulture), job => job.CompletedCharacterId ?? job.InstallerId, StringComparer.Ordinal);

        return industry.Outputs
            .Where(lot => deliveredBy.ContainsKey(lot.SourceId))
            .Select(lot => new CharacterItemFlow(deliveredBy[lot.SourceId], lot.TypeId, lot.Quantity, lot.At))
            .ToList();
    }

    // The listing fee share of the buy order is part of what the units cost.
    private static IEnumerable<Acquisition> MarketPurchases(IEnumerable<WalletTransaction> transactions, ListingFeeSplit listingFees, LotPools pools)
    {
        return transactions.Where(row => row.IsBuy).Select(row => MarketPurchase(row, listingFees.ShareOf(row), pools));
    }

    private static Acquisition MarketPurchase(WalletTransaction row, decimal listingFeeShare, LotPools pools)
    {
        var unitCost = row.UnitPrice > 0m ? row.UnitPrice - listingFeeShare / row.Quantity : (decimal?)null;
        var id = "tx:" + row.TransactionId.ToString(CultureInfo.InvariantCulture);

        return new Acquisition(id, row.TypeId, row.Quantity, unitCost, row.Date, LotOrigin.MarketPurchase) { Pool = pools.Of(row.OwnerCharacterId) };
    }

    // Every other type the traders hold is watched across the traders alone, so a gift or a direct trade with someone
    // else becomes a lot of theirs; types watched across all characters keep their own detection.
    private IReadOnlyList<DropCandidate> TradingDrops(
        HashSet<int> watchedElsewhere, Dictionary<int, DateTimeOffset> firstMarketActivity, LotPools pools, List<Acquisition> lots, List<Disposal> sales, List<LotTransfer> transfers,
        IReadOnlyList<CharacterQuantities> openingScans, OpeningEvidence evidence)
    {
        var traders = sources.Traders.All();

        if (TradingPool(pools) is not { } tradingPool)
        {
            return [];
        }

        var types = sources.Scans.TypesHeldBy(traders.Select(id => id.ToString(CultureInfo.InvariantCulture)).ToList()).Where(typeId => !watchedElsewhere.Contains(typeId)).ToList();
        var flows = new TradingFlows(traders, tradingPool, lots, sales, transfers);

        return UntradedGoods.Keep(AccountLevels.Find(new AccountLevels(sources).TradingLevels(types, flows, openingScans, evidence)), firstMarketActivity);
    }

    private HashSet<(long CharacterId, long OrderId)> OpenOrders(IReadOnlySet<long> ownCharacterIds)
    {
        return ownCharacterIds
            .SelectMany(id => (sources.Assets.Orders.Current(id.ToString(CultureInfo.InvariantCulture))?.Orders ?? []).Select(order => (id, order.OrderId)))
            .ToHashSet();
    }

    // The first order or transaction of each type by a trader.
    private Dictionary<int, DateTimeOffset> FirstMarketActivity(IReadOnlyList<PlacedOrder> orders, List<WalletTransaction> transactions)
    {
        var traders = sources.Traders.All();

        return orders.Where(order => traders.Contains(order.CharacterId)).Select(order => (order.TypeId, At: order.Issued))
            .Concat(transactions.Where(row => traders.Contains(row.OwnerCharacterId)).Select(row => (row.TypeId, At: row.Date)))
            .GroupBy(entry => entry.TypeId)
            .ToDictionary(group => group.Key, group => group.Min(entry => entry.At));
    }

    private string? TradingPool(LotPools pools)
    {
        var traders = sources.Traders.All();

        return traders.Count == 0 ? null : pools.Of(traders.First());
    }

    private static Disposal MarketDisposal(WalletTransaction sale, LotPools pools)
    {
        return new Disposal(ProvenanceLedger.MarketSaleId(sale), sale.TypeId, sale.Quantity, sale.Date) { Pool = pools.Of(sale.OwnerCharacterId), Seller = sale.OwnerCharacterId };
    }

    // A single-type purchase has a known unit cost; for mixed contracts the single prices are unknown.
    private static IEnumerable<Acquisition> ContractPurchases(IEnumerable<ContractView> views, LotPools pools)
    {
        foreach (var view in ContractGoods.Purchases(views))
        {
            var offered = ContractGoods.Offered(view).ToList();
            var singleType = offered.Select(item => item.TypeId).Distinct().Count() == 1;
            var unitCost = singleType ? view.Contract.Price / offered.Sum(item => item.Quantity) : null;
            var at = ContractGoods.PurchasedAt(view);

            foreach (var item in offered)
            {
                yield return new Acquisition(ContractGoods.SaleId(view.Contract.ContractId, item), item.TypeId, item.Quantity, unitCost, at, LotOrigin.ContractPurchase)
                {
                    Pool = pools.Of(view.Contract.AcceptorId),
                };
            }
        }
    }

    private static IEnumerable<Disposal> ContractDisposals(IEnumerable<ContractView> views, LotPools pools)
    {
        return ContractGoods.Sales(views)
            .SelectMany(view => ContractGoods.Offered(view)
                .Select(item => new Disposal(ContractGoods.SaleId(view.Contract.ContractId, item), item.TypeId, item.Quantity, ContractGoods.SoldAt(view))
                {
                    Pool = pools.Of(view.Contract.IssuerId),
                    Seller = view.Contract.IssuerId,
                }));
    }

    // Offered items go from the issuer to the acceptor, requested items the other way; within one pool nothing moves.
    private static IEnumerable<LotTransfer> Transfers(IEnumerable<ContractView> views, LotPools pools)
    {
        foreach (var view in ContractGoods.Internal(views))
        {
            var issuer = pools.Of(view.Contract.IssuerId);
            var acceptor = pools.Of(view.Contract.AcceptorId);

            if (issuer == acceptor)
            {
                continue;
            }

            foreach (var item in view.Items!)
            {
                var (from, to) = item.IsIncluded ? (issuer, acceptor) : (acceptor, issuer);
                yield return new LotTransfer(ContractGoods.SaleId(view.Contract.ContractId, item), item.TypeId, item.Quantity, ContractGoods.PurchasedAt(view), from, to);
            }
        }
    }
}
