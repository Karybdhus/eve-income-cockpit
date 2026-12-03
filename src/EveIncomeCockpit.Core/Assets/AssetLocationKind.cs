namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// What an asset's location id points to. <see cref="Item"/> means the asset sits inside another asset
/// (a ship, a container, a fitting slot).
/// </summary>
public enum AssetLocationKind
{
    Station,
    SolarSystem,
    Item,
    Other,
}
