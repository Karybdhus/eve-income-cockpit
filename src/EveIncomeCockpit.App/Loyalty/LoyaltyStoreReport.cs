using System.Globalization;

using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Loyalty;

/// <summary>
/// Loads the LP store page of a period: the detected store purchases, the sales of store items with their profit
/// (market sales, plus the store share of paid contracts in the profit total), and the points received, spent and
/// unassigned per store corporation. Points are no income; ISK per LP is a measure, never income.
/// </summary>
public sealed class LoyaltyStoreReport(
    TradingBook trading, ContractBook contracts, CharacterStore characters, WalletStore wallet, LoyaltyStore balances, PublicNameStore names, ItemTypeStore types, TimeProvider clock)
{
    public TimeProvider Clock => clock;

    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return wallet.JournalRange();
    }

    public LoyaltyStoreReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var known = characters.List();
        var own = known.Select(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture)).ToHashSet();
        var characterNames = known.ToDictionary(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture), character => character.Name);
        var ledger = trading.Load(own);
        var naming = new Naming(characterNames, names.All(), types.All());
        var allPurchases = ledger.Store.Purchases;
        var purchases = allPurchases.Where(result => period.Contains(result.Purchase.At)).Select(naming.PurchaseRow)
            .Concat(ledger.Store.UnmatchedPayments.Where(payment => period.Contains(payment.At)).Select(payment => StorePurchaseRow.Unmatched(payment, naming.Character(payment.CharacterId))))
            .OrderByDescending(row => row.At)
            .ToList();
        var sales = StoreSales(ledger, allPurchases, period, naming);
        var snapshots = balances.All().Where(snapshot => own.Contains(snapshot.CharacterId)).ToList();
        var movements = LoyaltyInflow.Movements(snapshots, allPurchases.Select(result => result.Purchase).ToList()).Where(movement => period.Contains(movement.At)).ToList();
        var contractProfit = ContractStoreProfit(contracts.Load(own, ledger.CoverBySale), period);
        var priced = sales.Where(row => row.Profit is not null).Select(row => (row.Sale.Sale.Date, row.Profit!.Value)).ToList();
        var size = TimeBuckets.SizeFor(period, priced.Select(item => item.Date), clock.GetUtcNow());

        return new LoyaltyStoreReportResult(
            purchases,
            sales,
            Corporations(movements, snapshots, naming),
            ProfitBySlot(priced, period, size),
            size,
            sales.Sum(row => row.Profit ?? 0m) + contractProfit,
            snapshots.Count > 0 ? movements.Sum(movement => movement.Received) : null,
            movements.Sum(movement => movement.Unassigned));
    }

    private static List<StoreSaleRow> StoreSales(TradingLedger ledger, IReadOnlyList<StorePurchaseResult> purchases, ReportingPeriod period, Naming naming)
    {
        var pointsPerUnit = purchases.ToDictionary(
            result => result.Purchase.Id, result => (decimal)result.Purchase.Offer.LpCost / result.Purchase.Offer.Quantity, StringComparer.Ordinal);

        return ledger.Sales
            .Where(sale => period.Contains(sale.Sale.Date) && sale.Cover?.QuantityFrom(LotOrigin.LoyaltyStore) > 0)
            .Select(sale =>
            {
                var uses = sale.Cover!.Uses.Where(use => use.Origin == LotOrigin.LoyaltyStore).ToList();
                var points = uses.Sum(use => pointsPerUnit.GetValueOrDefault(use.SourceId) * use.Quantity);

                return new StoreSaleRow(sale, naming.Character(sale.Sale.OwnerCharacterId), naming.Item(sale.Sale.TypeId), uses.Sum(use => use.Quantity), (long)Math.Round(points));
            })
            .OrderByDescending(row => row.Sale.Sale.Date)
            .ToList();
    }

    private static decimal ContractStoreProfit(ContractLedger ledger, ReportingPeriod period)
    {
        return ledger.Views
            .Where(view => view.Payment?.Entry is { } entry && period.Contains(entry.Date))
            .Select(view => ledger.IncomeByContract.GetValueOrDefault(view.Contract.ContractId))
            .Where(income => income is not null)
            .SelectMany(income => income!.Shares)
            .Where(share => share.Category == IncomeCategory.LoyaltyStore)
            .Sum(share => share.Amount);
    }

    private static List<LoyaltyCorporationRow> Corporations(List<LoyaltyMovement> movements, List<LoyaltySnapshot> snapshots, Naming naming)
    {
        var corporations = movements.Select(movement => movement.CorporationId)
            .Concat(snapshots.SelectMany(snapshot => snapshot.PointsByCorporation.Keys))
            .Distinct();

        return corporations
            .Select(corporationId => new LoyaltyCorporationRow(
                naming.Corporation(corporationId),
                movements.Where(movement => movement.CorporationId == corporationId).Sum(movement => movement.Received),
                movements.Where(movement => movement.CorporationId == corporationId).Sum(movement => movement.Spent),
                movements.Where(movement => movement.CorporationId == corporationId).Sum(movement => movement.Unassigned),
                LoyaltyInflow.CurrentBalance(snapshots, corporationId)))
            .Where(row => row.Received != 0 || row.Spent != 0 || row.Unassigned != 0 || row.Balance != 0)
            .OrderByDescending(row => row.Received + row.Spent)
            .ThenByDescending(row => row.Balance)
            .ToList();
    }

    // The chart runs from the first sale to the end of the period or today, so a single sale is one column among others.
    private List<(DateTime Start, decimal Profit)> ProfitBySlot(List<(DateTimeOffset At, decimal Value)> values, ReportingPeriod period, BucketSize size)
    {
        if (values.Count == 0)
        {
            return [];
        }

        var slots = values
            .GroupBy(item => TimeBuckets.StartOf(item.At, size, clock.LocalTimeZone))
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Value));
        var end = TimeBuckets.StartOf(period.To < clock.GetUtcNow() ? period.To.AddTicks(-1) : clock.GetUtcNow(), size, clock.LocalTimeZone);
        slots.TryAdd(end, 0m);

        return slots.OrderBy(slot => slot.Key).Select(slot => (slot.Key, slot.Value)).ToList();
    }

    private sealed class Naming(IReadOnlyDictionary<long, string> characters, IReadOnlyDictionary<long, string> corporations, IReadOnlyDictionary<int, ItemType> types)
    {
        public string Character(long characterId)
        {
            return characters.GetValueOrDefault(characterId) ?? characterId.ToString(CultureInfo.InvariantCulture);
        }

        public string Corporation(long corporationId)
        {
            return corporations.GetValueOrDefault(corporationId) ?? UiText.CorporationNotFetched(corporationId);
        }

        public string Item(int typeId)
        {
            return types.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : UiText.UnknownType(typeId);
        }

        public StorePurchaseRow PurchaseRow(StorePurchaseResult result)
        {
            var purchase = result.Purchase;
            var recipe = string.Join(", ", purchase.RequiredItems.Select(item => UiText.Quantity(item.Quantity) + " × " + Item(item.TypeId)));

            return new StorePurchaseRow(purchase.At, Character(purchase.CharacterId), Corporation(purchase.CorporationId), Item(purchase.Offer.TypeId),
                purchase.Units, purchase.LpSpent, purchase.IskPaid, recipe, result.RecipeCost, Matched: true);
        }
    }
}
