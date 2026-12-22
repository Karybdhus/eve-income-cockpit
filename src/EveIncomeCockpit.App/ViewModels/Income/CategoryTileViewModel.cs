using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// One category tile on the income page. Clicking it filters the payments; "all" has no category.
/// </summary>
public sealed partial class CategoryTileViewModel(IncomeCategory? category, string name, string value, IBrush marker, bool isUnknown)
    : ObservableObject
{
    [ObservableProperty]
    private bool _isSelected;

    public IncomeCategory? Category { get; } = category;

    /// <summary>The cash flow group of a tile in the income or expense view.</summary>
    public CashFlowGroup? Group { get; init; }

    /// <summary>Explains the tile's figure on hover; empty for a tile that needs no explanation.</summary>
    public string Hint { get; init; } = "";

    public bool HasHint => Hint.Length > 0;

    public string Name { get; } = name;

    public string Value { get; } = value;

    public IBrush Marker { get; } = marker;

    public bool IsUnknown { get; } = isUnknown;
}
