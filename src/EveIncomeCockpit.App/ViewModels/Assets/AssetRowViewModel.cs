using EveIncomeCockpit.App.Assets;

namespace EveIncomeCockpit.App.ViewModels.Assets;

/// <summary>
/// One stack in the asset table. A missing price shows as such, never as 0.
/// </summary>
public sealed class AssetRowViewModel(AssetListRow row)
{
    public string Item { get; } = row.ItemName;

    public string Quantity { get; } = UiText.Quantity(row.Quantity);

    public long QuantityValue { get; } = row.Quantity;

    public string Place { get; } = row.PlaceName;

    public string Container { get; } = row.Container;

    public string Character { get; } = row.CharacterName;

    public string Value { get; } = row.Value is { } value
        ? UiText.TableIsk(value) + (row.IsFallbackPrice ? UiText.FallbackPriceMark : "")
        : row.IsBlueprintCopy ? UiText.BlueprintCopy : row.IsBlueprintOriginal ? UiText.BlueprintOriginalInLibrary : UiText.NoPrice;

    public decimal ValueSort { get; } = row.Value ?? -1m;

    public bool IsUnpriced { get; } = row.Value is null;
}
