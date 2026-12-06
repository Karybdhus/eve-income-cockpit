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
        [WealthCategory.Wallet] = SeriesPalette.Blue,
        [WealthCategory.Ships] = SeriesPalette.Orange,
        [WealthCategory.Modules] = SeriesPalette.Aqua,
        [WealthCategory.RawMaterials] = SeriesPalette.Yellow,
        [WealthCategory.BuyOrderEscrow] = SeriesPalette.Magenta,
        [WealthCategory.Other] = SeriesPalette.Grey,
    };

    public static IBrush For(WealthCategory category)
    {
        return Brushes[category];
    }
}
