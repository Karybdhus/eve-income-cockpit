using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

using EveIncomeCockpit.App.Platform;
using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Hosts the shell. The operating system's scaling sizes everything; the app adds no zoom of its own.
/// Remembers its normal bounds, so a restart opens the window where the user left it.
/// </summary>
public sealed partial class MainWindow : Window
{
    private WindowPlacement? _normalBounds;

    public MainWindow()
    {
        InitializeComponent();
        Title = UiText.WindowTitle;
        Icon = new WindowIcon(AssetLoader.Open(EditionIcons.Window));
        PositionChanged += (_, _) => RememberNormalBounds();
    }

    /// <summary>Applies the last session's placement before the window is shown; a lost monitor centres it.</summary>
    public void Restore(WindowPlacement? placement)
    {
        if (placement is null)
        {
            return;
        }

        var screens = Screens.All.Select(screen => (screen.WorkingArea, screen.Scaling)).ToList();
        var reachable = placement.IsReachableOn(screens);
        var target = reachable ? placement : placement with { X = 0, Y = 0 };

        if (Screens.Primary is { } primary)
        {
            (Width, Height) = target.SizeWithin(reachable ? WidestArea(screens) : primary.WorkingArea, primary.Scaling);
        }
        else
        {
            (Width, Height) = (target.Width, target.Height);
        }

        WindowStartupLocation = reachable ? WindowStartupLocation.Manual : WindowStartupLocation.CenterScreen;

        if (reachable)
        {
            Position = new PixelPoint(placement.X, placement.Y);
        }

        _normalBounds = target with { Width = Width, Height = Height, Maximized = false };
        WindowState = placement.Maximized ? WindowState.Maximized : WindowState.Normal;
    }

    /// <summary>The placement to store on exit: the normal bounds plus whether the window is maximized now.</summary>
    public WindowPlacement Placement()
    {
        var normal = _normalBounds ?? new WindowPlacement(Position.X, Position.Y, Width, Height, Maximized: false);

        return normal with { Maximized = WindowState == WindowState.Maximized };
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ClientSizeProperty || change.Property == WindowStateProperty)
        {
            RememberNormalBounds();
        }
    }

    // Maximized and minimized bounds are not what the user chose; only a normal window updates the memory.
    private void RememberNormalBounds()
    {
        if (WindowState == WindowState.Normal && IsVisible)
        {
            _normalBounds = new WindowPlacement(Position.X, Position.Y, ClientSize.Width, ClientSize.Height, Maximized: false);
        }
    }

    // A window spanning several monitors is limited by the largest one, not by the primary screen.
    private static PixelRect WidestArea(List<(PixelRect WorkingArea, double Scaling)> screens)
    {
        return screens.Count == 0 ? new PixelRect(0, 0, int.MaxValue, int.MaxValue) : screens.MaxBy(screen => screen.WorkingArea.Width).WorkingArea;
    }
}
