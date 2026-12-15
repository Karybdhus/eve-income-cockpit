using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.App.Contracts;

/// <summary>
/// All stored contracts with their purpose and payment, the income of the paid ones and which own
/// characters saw each contract.
/// </summary>
public sealed record ContractLedger(
    IReadOnlyList<ContractView> Views,
    IReadOnlyDictionary<long, ContractIncome> IncomeByContract,
    IReadOnlyDictionary<long, IReadOnlyList<string>> Observers)
{
    private readonly Lazy<Dictionary<long, ContractView>> _byId = new(() => Views.ToDictionary(view => view.Contract.ContractId));

    /// <summary>Contracts whose purpose the user set by hand.</summary>
    public IReadOnlySet<long> ManualPurposes { get; init; } = new HashSet<long>();

    /// <summary>Broker fees and taxes the journal booked for contracts.</summary>
    public IReadOnlyList<ContractFee> Fees { get; init; } = [];

    public static ContractLedger Empty { get; } = new([], new Dictionary<long, ContractIncome>(), new Dictionary<long, IReadOnlyList<string>>());

    /// <summary>The stored contract with that id, or null when no own character has seen it.</summary>
    public ContractView? ViewOf(long contractId)
    {
        return _byId.Value.GetValueOrDefault(contractId);
    }

    /// <summary>The income a journal entry proves through its contract, if it is that contract's payment.</summary>
    public ContractIncome? IncomeOf(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.ContextIdType != "contract_id" || entry.ContextId is not { } contractId)
        {
            return null;
        }

        var paidBy = _byId.Value.GetValueOrDefault(contractId)?.Payment?.Entry;
        var isThePayment = paidBy is not null && paidBy.Id == entry.Id && paidBy.OwnerCharacterId == entry.OwnerCharacterId;

        return isThePayment ? IncomeByContract.GetValueOrDefault(contractId) : null;
    }
}
