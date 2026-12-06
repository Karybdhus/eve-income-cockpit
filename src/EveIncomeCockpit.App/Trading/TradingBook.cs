using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// Every market sale of the own characters with its FIFO lots, its linked sales tax and listing fee share, plus
/// the broker fees and courier rewards that are running costs of trading.
/// </summary>
public sealed class TradingBook(ProvenanceBook provenance, ContractBook contracts, WalletStore wallet)
{
    public TradingLedger Load(IReadOnlySet<long> ownCharacterIds)
    {
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        var ledger = provenance.Load(ownCharacterIds);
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

                return new TradeResult(sale, ledger.CoverBySale.GetValueOrDefault(ProvenanceLedger.MarketSaleId(sale)), tax, ledger.ListingFees.ShareOf(sale));
            })
            .ToList();

        return new TradingLedger(sales, ledger.ListingFees.Running, CourierCosts.Of(contracts.Load(ownCharacterIds).Views, ownCharacterIds), ledger.Remaining)
        {
            CoverBySale = ledger.CoverBySale,
            Industry = ledger.Industry,
        };
    }
}
