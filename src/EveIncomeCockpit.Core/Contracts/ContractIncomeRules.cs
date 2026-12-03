using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// Decides whether a paid contract is income and in which categories. Sales and buybacks count by their
/// items; a courier job counts as service once the user's character delivered it and was paid. Internal,
/// purchase and other contracts never are income, and nothing counts without a proven payment.
/// </summary>
public static class ContractIncomeRules
{
    public static ContractIncome? Of(
        ContractView view,
        IReadOnlySet<long> ownCharacterIds,
        ItemFacts facts)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        if (view.Payment?.Entry is not { Amount: { } receipt })
        {
            return null;
        }

        return view.Purpose switch
        {
            ContractPurpose.Buyback or ContractPurpose.Sale when view.Items is { } items
                => ContractIncomeSplit.Split(receipt, items, facts, view.Contract.DateIssued),
            ContractPurpose.Courier when IsDeliveredByOwnCharacter(view.Contract, ownCharacterIds)
                => new ContractIncome([new IncomeShare(IncomeCategory.Service, receipt)], ByQuantity: false),
            _ => null,
        };
    }

    private static bool IsDeliveredByOwnCharacter(Contract contract, IReadOnlySet<long> own)
    {
        return contract.Status == ContractStatus.Finished && own.Contains(contract.AcceptorId);
    }
}
