using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// A card heading with an "i" marker that shows its explanation on hover, so the card body stays free for the data
/// (user, 2026-12-12: help texts as tooltips instead of text in the panels).
/// </summary>
public sealed class HintedHeading : StackPanel
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<HintedHeading, string?>(nameof(Text));

    public static readonly StyledProperty<string?> HintProperty =
        AvaloniaProperty.Register<HintedHeading, string?>(nameof(Hint));

    private readonly TextBlock _heading = new();
    private readonly TextBlock _marker = new() { Text = "ⓘ", VerticalAlignment = VerticalAlignment.Center };

    public HintedHeading()
    {
        Orientation = Orientation.Horizontal;
        Spacing = 8;
        _heading.Classes.Add("h2");
        _marker.Classes.Add("hint");
        Children.Add(_heading);
        Children.Add(_marker);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string? Hint
    {
        get => GetValue(HintProperty);
        set => SetValue(HintProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);

        if (change.Property == TextProperty)
        {
            _heading.Text = Text;
        }
        else if (change.Property == HintProperty)
        {
            ToolTip.SetTip(_marker, Hint);
            ToolTip.SetShowDelay(_marker, 100);
            _marker.IsVisible = !string.IsNullOrEmpty(Hint);
        }
    }
}
