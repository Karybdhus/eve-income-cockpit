using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Finds the courier contracts that cost the user money: issued by an own character, carried by someone else,
/// and finished (reward paid) or failed (collateral received). Hauling between own characters moves no money.
/// </summary>
public static class CourierCosts
{
    public static IReadOnlyList<CourierEvent> Of(IEnumerable<ContractView> views, IReadOnlySet<long> ownCharacterIds)
    {
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        return views
            .Select(view => view.Contract)
            .Where(contract => contract.Type == ContractType.Courier && !contract.ForCorporation
                && ownCharacterIds.Contains(contract.IssuerId) && !ownCharacterIds.Contains(contract.AcceptorId))
            .Select(EventOf)
            .OfType<CourierEvent>()
            .ToList();
    }

    private static CourierEvent? EventOf(Contract contract)
    {
        var at = contract.DateCompleted ?? contract.DateExpired;

        return contract.Status switch
        {
            ContractStatus.Finished or ContractStatus.FinishedIssuer or ContractStatus.FinishedContractor
                when contract.Reward is { } reward => new CourierEvent(contract.ContractId, at, reward, 0m),
            ContractStatus.Failed when contract.Collateral is { } collateral => new CourierEvent(contract.ContractId, at, 0m, collateral),
            _ => null,
        };
    }
}
