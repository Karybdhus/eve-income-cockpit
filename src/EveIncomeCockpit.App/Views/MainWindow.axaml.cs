using Avalonia.Controls;

using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Hosts the shell and tells it which monitor the window is on, so the zoom follows the screen.
/// </summary>
public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Opened += (_, _) => ReportScreen();
        DataContextChanged += (_, _) => ReportScreen();
        PositionChanged += (_, _) => ReportScreen();
    }

    private void ReportScreen()
    {
        if (DataContext is not ShellViewModel shell)
        {
            return;
        }

        var screen = Screens.ScreenFromWindow(this);

        if (screen is null)
        {
            shell.UseScreen(ScreenInfo.Unknown);
            return;
        }

        var key = screen.DisplayName ?? screen.Bounds.ToString();
        shell.UseScreen(new ScreenInfo(key, screen.Bounds.Width, screen.Bounds.Height, screen.Scaling));
    }
}
