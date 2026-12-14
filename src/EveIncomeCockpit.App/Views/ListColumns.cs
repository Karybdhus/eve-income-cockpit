using Avalonia;
using Avalonia.Controls;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Lets the rows of a compact list and its <see cref="ListHeader"/> share their column widths: every column that is
/// not stretching joins a size group named after its position. The card around head and rows sets
/// <c>Grid.IsSharedSizeScope</c>, so two lists on one page keep their own widths.
/// </summary>
public static class ListColumns
{
    public static readonly AttachedProperty<bool> SharedProperty =
        AvaloniaProperty.RegisterAttached<Grid, bool>("Shared", typeof(ListColumns));

    static ListColumns()
    {
        SharedProperty.Changed.AddClassHandler<Grid>((grid, _) => Share(grid));
    }

    public static bool GetShared(Grid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);

        return grid.GetValue(SharedProperty);
    }

    public static void SetShared(Grid grid, bool value)
    {
        ArgumentNullException.ThrowIfNull(grid);
        grid.SetValue(SharedProperty, value);
    }

    private static void Share(Grid grid)
    {
        if (!GetShared(grid))
        {
            return;
        }

        for (var index = 0; index < grid.ColumnDefinitions.Count; index++)
        {
            var column = grid.ColumnDefinitions[index];
            column.SharedSizeGroup = column.Width.IsStar ? null : $"ListColumn{index}";
        }
    }
}
