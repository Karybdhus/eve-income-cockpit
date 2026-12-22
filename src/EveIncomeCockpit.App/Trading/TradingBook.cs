using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// Every market sale of the own characters with its FIFO lots, its linked sales tax and listing fee share, plus
/// the broker fees (less GM refunds) that are running costs of trading and the courier rewards, which are costs of the whole account.
/// </summary>
public sealed class TradingBook(
    ProvenanceBook provenance,
    ContractBook contracts,
    WalletStore wallet,
    AssignmentStore? assignments = null,
    DataVersion? version = null,
    TradingCharacterStore? traders = null)
{
    private readonly VersionedCache<TradingLedger> _cache = new(version);

    /// <summary>Built from the whole history, so a result is kept until the database changes.</summary>
    public TradingLedger Load(IReadOnlySet<long> ownCharacterIds)
    {
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        return _cache.Get(ownCharacterIds, () => Build(ownCharacterIds));
    }

    private TradingLedger Build(IReadOnlySet<long> ownCharacterIds)
    {
        var ledger = provenance.Load(ownCharacterIds);
        var trading = traders?.All() ?? new HashSet<long>();

        // Without any trader marked nobody's sales are told apart, as before traders existed.
        bool IsResale(long sellerId) => trading.Count > 0 && !trading.Contains(sellerId);

        var journal = wallet.Journal(DateTimeOffset.MinValue, DateTimeOffset.MaxValue);
        var taxes = SalesTaxLinks.Link(journal);
        var saleEntries = journal
            .Where(entry => entry.RefType == "market_transaction" && entry.ContextIdType == "market_transaction_id" && entry.ContextId is not null)
            .GroupBy(entry => (entry.OwnerCharacterId, entry.ContextId!.Value))
            .ToDictionary(group => group.Key, group => group.First());

        var sales = ledger.MarketSales
            .Select(sale =>
            {
                var entry = saleEntries.GetValueOrDefault((sale.OwnerCharacterId, sale.TransactionId));
                var tax = entry is null ? null : taxes.GetValueOrDefault((entry.OwnerCharacterId, entry.Id))?.Amount;

                return new TradeResult(sale, ledger.CoverBySale.GetValueOrDefault(ProvenanceLedger.MarketSaleId(sale)), tax, ledger.ListingFees.ShareOf(sale))
                {
                    IsResale = IsResale(sale.OwnerCharacterId),
                };
            })
            .ToList();

        return new TradingLedger(sales, ledger.ListingFees.Running, CourierCosts.Of(contracts.Load(ownCharacterIds).Views, ownCharacterIds), ledger.Remaining)
        {
            CoverBySale = ledger.CoverBySale,
            Industry = ledger.Industry,
            PlanetaryPurchases = ledger.PlanetaryPurchases,
            PlanetaryLevels = ledger.PlanetaryLevels,
            Store = ledger.Store,
            OrderFees = ledger.ListingFees.Fees,
            FeeRefunds = AutomaticRefunds(journal, ownCharacterIds),
        };
    }

    // A payment the user already decided on keeps that decision, so a refund assigned by hand is not counted twice.
    private List<FeeRefund> AutomaticRefunds(IReadOnlyList<JournalEntry> journal, IReadOnlySet<long> ownCharacterIds)
    {
        var decided = assignments?.All() ?? new Dictionary<(long CharacterId, long RefId), ManualAssignment>();

        return FeeRefunds.Find(journal, ownCharacterIds)
            .Where(refund => !decided.ContainsKey((refund.OwnerCharacterId, refund.JournalRefId)))
            .ToList();
    }
}
