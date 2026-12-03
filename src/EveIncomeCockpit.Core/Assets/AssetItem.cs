namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// One asset row as ESI reports it. Fitted modules, cargo and container contents are rows of their own whose
/// location is the ship or container item; a container's value never includes its contents.
/// </summary>
public sealed record AssetItem(
    long ItemId,
    int TypeId,
    long LocationId,
    AssetLocationKind LocationKind,
    string LocationFlag,
    long Quantity,
    bool IsSingleton,
    bool IsBlueprintCopy);
