using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace EveIncomeCockpit.App.Charts;

/// <summary>How a legend entry draws its sample, matching how the chart draws the series.</summary>
public enum LegendMark
{
    Fill,
    LightFill,
    Band,
    Bar,
    Line,
    DashedLine,
    DashedBox,
    Hatched,
}

/// <summary>
/// One legend entry: a sample drawn like the series in the chart, and its name. Legends explain by sample, not by
/// colour words, so they read in every theme and with colour-vision deficiencies.
/// </summary>
public sealed class LegendItem : StackPanel
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<LegendItem, string?>(nameof(Text));

    public static readonly StyledProperty<IBrush?> BrushProperty =
        AvaloniaProperty.Register<LegendItem, IBrush?>(nameof(Brush));

    public static readonly StyledProperty<LegendMark> MarkProperty =
        AvaloniaProperty.Register<LegendItem, LegendMark>(nameof(Mark));

    private readonly LegendSample _sample = new();
    private readonly SelectableTextBlock _label = new() { VerticalAlignment = VerticalAlignment.Center };

    public LegendItem()
    {
        Orientation = Orientation.Horizontal;
        Spacing = 6;
        Margin = new Thickness(0, 0, 20, 4);
        _label.Classes.Add("muted");
        Children.Add(_sample);
        Children.Add(_label);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public IBrush? Brush
    {
        get => GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    public LegendMark Mark
    {
        get => GetValue(MarkProperty);
        set => SetValue(MarkProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);

        if (change.Property == TextProperty)
        {
            _label.Text = Text;
        }
        else if (change.Property == BrushProperty)
        {
            _sample.Brush = Brush;
        }
        else if (change.Property == MarkProperty)
        {
            _sample.Mark = Mark;
        }
    }
}
