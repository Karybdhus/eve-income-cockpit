using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App.Assets;

/// <summary>
/// One stack in the asset list, already named. <see cref="Value"/> is null without a price; the price source
/// and the doubtful flag only label the value.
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
    PriceSource? PriceSource,
    bool IsDoubtfulPrice,
    bool IsBlueprintCopy,
    bool IsPrime);
