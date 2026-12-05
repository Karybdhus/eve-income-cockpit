namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// The value still offered in the user's open sales and buybacks: the latest known state, not a history.
/// It is read-only: pending value is never income, and a contract with any payment evidence is not pending.
/// A sale or buyback set by hand on a contract without a price has no value to count.
/// </summary>
public static class ContractPending
{
    public static bool IsPending(ContractView view, IReadOnlySet<long> ownCharacterIds, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        var contract = view.Contract;

        return view.Purpose is ContractPurpose.Sale or ContractPurpose.Buyback
            && ownCharacterIds.Contains(contract.IssuerId)
            && contract.Status == ContractStatus.Outstanding
            && contract.DateExpired > now
            && contract.Price is not null
            && view.Payment is null;
    }

    public static decimal Total(IEnumerable<ContractView> views, IReadOnlySet<long> ownCharacterIds, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(views);

        return views.Where(view => IsPending(view, ownCharacterIds, now)).Sum(view => view.Contract.Price!.Value);
    }
}
