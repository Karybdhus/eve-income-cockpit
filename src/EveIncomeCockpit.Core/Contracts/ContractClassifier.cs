namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// Sorts a contract into a purpose. The direction comes from the item lines (offered or asked), never from
/// the price; without known items an item contract stays <see cref="ContractPurpose.Other"/>. A courier job
/// is never a buyback, and a contract between the user's own characters is always internal.
/// </summary>
public static class ContractClassifier
{
    public static ContractPurpose Classify(Contract contract, IReadOnlyList<ContractItem>? items, IReadOnlySet<long> ownCharacterIds)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        if (IsInternal(contract, ownCharacterIds))
        {
            return ContractPurpose.Internal;
        }

        if (contract.Type == ContractType.Courier)
        {
            return ContractPurpose.Courier;
        }

        if (contract.Type != ContractType.ItemExchange || contract.ForCorporation || contract.Price is not > 0m)
        {
            return ContractPurpose.Other;
        }

        return ItemDirection(contract, items, ownCharacterIds);
    }

    private static bool IsInternal(Contract contract, IReadOnlySet<long> own)
    {
        var otherSideOwn = own.Contains(contract.AcceptorId) || own.Contains(contract.AssigneeId);

        return own.Contains(contract.IssuerId) && otherSideOwn && !contract.ForCorporation;
    }

    private static ContractPurpose ItemDirection(Contract contract, IReadOnlyList<ContractItem>? items, IReadOnlySet<long> own)
    {
        var onlyOffered = items is { Count: > 0 } && items.All(item => item.IsIncluded);

        if (!onlyOffered)
        {
            return ContractPurpose.Other;
        }

        if (own.Contains(contract.IssuerId))
        {
            return contract.AssigneeId == contract.IssuerCorporationId ? ContractPurpose.Buyback : ContractPurpose.Sale;
        }

        return own.Contains(contract.AcceptorId) ? ContractPurpose.Purchase : ContractPurpose.Other;
    }
}
