namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// A contract with what the app knows about it: its items (null while unknown), its purpose and its payment.
/// </summary>
public sealed record ContractView(Contract Contract, IReadOnlyList<ContractItem>? Items, ContractPurpose Purpose, ContractPayment? Payment)
{
    public static ContractView Of(
        Contract contract,
        IReadOnlyList<ContractItem>? items,
        IReadOnlySet<long> ownCharacterIds,
        IReadOnlyDictionary<long, ContractPayment> payments)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(payments);

        return new ContractView(contract, items, ContractClassifier.Classify(contract, items, ownCharacterIds),
            payments.GetValueOrDefault(contract.ContractId));
    }
}
