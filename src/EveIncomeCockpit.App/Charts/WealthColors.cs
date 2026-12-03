using Avalonia.Media;

using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// One fixed colour per wealth slice, taken from the same checked series palette as the income chart.
/// </summary>
public static class WealthColors
{
    private static readonly Dictionary<WealthCategory, IBrush> Brushes = new()
    {
        [WealthCategory.Wallet] = Brush("#3987e5"),
        [WealthCategory.Ships] = Brush("#d95926"),
        [WealthCategory.Modules] = Brush("#199e70"),
        [WealthCategory.RawMaterials] = Brush("#c98500"),
        [WealthCategory.BuyOrderEscrow] = Brush("#d55181"),
        [WealthCategory.Other] = Brush("#8a96a6"),
    };

    public static IBrush For(WealthCategory category)
    {
        return Brushes[category];
    }

    private static SolidColorBrush Brush(string hex)
    {
        return new SolidColorBrush(Color.Parse(hex));
    }
}
