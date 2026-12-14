using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// The column heads above a compact list in a card, styled like the heads of the tables and underlined. The heads
/// take the list's column layout and share the column widths with its rows (<see cref="ListColumns"/>), so every
/// head sits over its figures; heads right of the last stretching column are right-aligned like the figures below them.
/// </summary>
public sealed class ListHeader : Grid
{
    public static readonly StyledProperty<string> LayoutProperty =
        AvaloniaProperty.Register<ListHeader, string>(nameof(Layout), "*,Auto,Auto");

    public ListHeader()
    {
        ColumnSpacing = 12;
    }

    /// <summary>The same column definitions as the rows of the list, such as "*,Auto,Auto".</summary>
    public string Layout
    {
        get => GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();

        var heads = Children.OfType<TextBlock>().ToList();
        ColumnDefinitions = ColumnDefinitions.Parse(Layout);
        RowDefinitions = RowDefinitions.Parse("Auto,Auto");
        ListColumns.SetShared(this, true);

        var stretching = ColumnDefinitions.ToList().FindLastIndex(column => column.Width.IsStar);

        for (var index = 0; index < heads.Count; index++)
        {
            SetColumn(heads[index], index);
            heads[index].Classes.Add("colhead");
            heads[index].HorizontalAlignment = index > stretching ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        }

        var line = new Border { Margin = new Thickness(0, 6, 0, 2) };
        line.Classes.Add("colline");
        SetRow(line, 1);
        SetColumnSpan(line, ColumnDefinitions.Count);
        Children.Add(line);
    }
}
