using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App.Assets;

/// <summary>
/// One stack in the asset list, already named. <see cref="Value"/> is null without a price.
/// </summary>
public sealed record AssetListRow(
    string CharacterId,
    string CharacterName,
    string ItemName,
    long Quantity,
    string PlaceName,
    long? PlaceId,
    string Container,
    WealthCategory Category,
    decimal? UnitPrice,
    decimal? Value,
    bool IsFallbackPrice,
    bool IsBlueprintCopy,
    bool IsBlueprintOriginal,
    bool IsPrime);
