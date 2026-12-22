using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using EveIncomeCockpit.App.Platform;

namespace EveIncomeCockpit.App.Views;

public sealed partial class ShellView : UserControl
{
    public ShellView()
    {
        InitializeComponent();
        Logo.Source = new Bitmap(AssetLoader.Open(EditionIcons.Sidebar));
        PageHost.PropertyChanged += OnPageHostPropertyChanged;
        PageScroller.ScrollChanged += OnPageScrolled;
    }

    // All pages share one scroll viewer. Without this, a new page opens at the offset the last page was scrolled
    // to, and its heading sits hidden under the header or a notice above the page.
    private void OnPageHostPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentControl.ContentProperty)
        {
            PageScroller.Offset = default;
        }
    }

    // Only past one screen height: a short scroll is undone just as fast with the wheel.
    private void OnPageScrolled(object? sender, ScrollChangedEventArgs e)
    {
        BackToTop.IsVisible = PageScroller.Offset.Y > PageScroller.Viewport.Height;
    }

    private void OnBackToTopClick(object? sender, RoutedEventArgs e)
    {
        PageScroller.Offset = default;
    }
}
