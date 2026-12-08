using Avalonia.Controls;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Hosts the shell. The operating system's scaling sizes everything; the app adds no zoom of its own.
/// </summary>
public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }
}
