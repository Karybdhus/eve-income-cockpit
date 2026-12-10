namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// One public contract of a snapshot, with only what blueprint pricing needs.
/// </summary>
public sealed record PublicContract(long ContractId, bool IsItemExchange, decimal Price, DateTimeOffset ExpiresAt);

/// <summary>
/// One item line of a public contract. <see cref="MaterialEfficiency"/> and <see cref="TimeEfficiency"/> are null
/// for anything that is not a blueprint.
/// </summary>
public sealed record PublicContractItem(
    long ContractId,
    int TypeId,
    long Quantity,
    bool IsIncluded,
    bool IsBlueprintCopy,
    int? MaterialEfficiency,
    int? TimeEfficiency);
