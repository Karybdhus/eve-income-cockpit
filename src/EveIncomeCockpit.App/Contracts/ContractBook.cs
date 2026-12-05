using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Contracts;

/// <summary>
/// Puts the stored contracts together with the journal: purpose (a manual one wins), proven payment and, for paid sales,
/// buybacks and courier jobs, how the receipt counts as income. Shared by income, wealth and contract pages.
/// </summary>
public sealed class ContractBook(ContractStore contracts, WalletStore wallet, ItemTypeStore types, PriceStore prices, ContractPurposeStore? purposes = null)
{
    private static readonly HashSet<string> FeeTypes = ["contract_brokers_fee", "contract_sales_tax", "contract_deposit_sales_tax"];

    public (DateTimeOffset Oldest, DateTimeOffset Newest)? IssuedRange()
    {
        return contracts.IssuedRange();
    }

    /// <summary>Whether the character's contract list was ever read; until then its open contracts are unknown.</summary>
    public bool HasRead(string characterId)
    {
        return contracts.ConfirmedAt(characterId) is not null;
    }

    public ContractLedger Load(IReadOnlySet<long> ownCharacterIds)
    {
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        var journal = wallet.Journal(DateTimeOffset.MinValue, DateTimeOffset.MaxValue);
        var payments = ContractPayment.Match(journal, ownCharacterIds);
        var manual = purposes?.All() ?? new Dictionary<long, ContractPurpose>();
        var views = contracts.All()
            .Select(stored => ContractView.Of(stored.Contract, stored.Items, ownCharacterIds, payments))
            .Select(view => manual.TryGetValue(view.Contract.ContractId, out var purpose) ? view with { Purpose = purpose } : view)
            .ToList();

        var knownTypes = types.All();
        var book = prices.Book();
        var marketPurchases = wallet.FirstPurchases();
        var contractPurchases = ContractGoods.FirstPurchases(views);
        var facts = new ItemFacts(knownTypes.GetValueOrDefault, typeId => book.Find(typeId)?.Price,
            typeId => FirstPurchase(marketPurchases, contractPurchases, typeId));
        var incomes = new Dictionary<long, ContractIncome>();

        foreach (var view in views)
        {
            if (ContractIncomeRules.Of(view, ownCharacterIds, facts) is { } income)
            {
                incomes[view.Contract.ContractId] = income;
            }
        }

        return new ContractLedger(views, incomes, contracts.Observers())
        {
            ManualPurposes = manual.Keys.ToHashSet(),
            Fees = FeesOf(journal),
        };
    }

    // Goods bought before, on the market or through a contract, are trade whose margin the contract alone cannot show.
    private static DateTimeOffset? FirstPurchase(
        IReadOnlyDictionary<int, DateTimeOffset> market, IReadOnlyDictionary<int, DateTimeOffset> contract, int typeId)
    {
        DateTimeOffset? first = market.TryGetValue(typeId, out var bought) ? bought : null;

        if (contract.TryGetValue(typeId, out var received) && (first is null || received < first))
        {
            first = received;
        }

        return first;
    }

    private static List<ContractFee> FeesOf(IEnumerable<JournalEntry> journal)
    {
        return journal
            .Where(entry => FeeTypes.Contains(entry.RefType) && entry.ContextIdType == "contract_id" && entry.ContextId is not null && entry.Amount is < 0m)
            .Select(entry => new ContractFee(entry.ContextId!.Value, entry.Date, entry.Amount!.Value))
            .ToList();
    }

    /// <summary>Sets a manual purpose, or returns the contract to the automatic one when null.</summary>
    public void SetPurpose(long contractId, ContractPurpose? purpose)
    {
        purposes?.Set(contractId, purpose);
    }
}
