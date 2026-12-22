using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.App.Income;

/// <summary>
/// A journal entry, how it was classified, the user's decision about it (if any), the paid contract it proves
/// (if any) and which of the user's characters it belongs to.
/// </summary>
public sealed record ClassifiedEntry(
    JournalEntry Entry,
    JournalClassification Classification,
    string CharacterName,
    ManualAssignment? Assignment = null,
    ContractIncome? Contract = null)
{
    /// <summary>
    /// What stands behind the entry, such as "Tritanium × 1.000" for a market sale, the skill of a skill purchase or
    /// the items of a contract; null when the entry names nothing or it is not stored.
    /// </summary>
    public string? Detail { get; init; }

    public IReadOnlyList<IncomeShare> Shares { get; } = WalletIncome.SharesOf(Entry, Classification, Assignment, Contract);

    public IncomeCategory? Category => WalletIncome.CategoryOf(Shares);

    /// <summary>Both parties are the user's own characters; a buy order names its owner twice.</summary>
    public bool IsBetweenOwnCharacters { get; init; }

    /// <summary>Whether the entry is money in, money out or neither, and of which kind.</summary>
    public CashFlowGroup FlowGroup => CashFlow.GroupOf(Entry, Classification, Assignment, Contract is not null, IsBetweenOwnCharacters);

    /// <summary>For a market sale: the category its goods' origin counts towards; null for every other entry.</summary>
    public IncomeCategory? SaleOrigin { get; init; }

    /// <summary>
    /// The category the mixed list shows and filters the entry under. Unlike <see cref="Category"/> it also covers the
    /// sales, purchases and fees of an activity, whose profit is counted elsewhere.
    /// </summary>
    public IncomeCategory? ListedCategory => Category ?? (FlowGroup == CashFlowGroup.MarketSales ? SaleOrigin : null) ?? CashFlow.ActivityOf(FlowGroup, Classification);

    public bool IsOpen => WalletIncome.IsUnassigned(Shares);

    /// <summary>Counted through a contract's items: the category is an assumption, not a proven origin.</summary>
    public bool IsContractAssumption => Contract is not null && ReferenceEquals(Shares, Contract.Shares);
}
