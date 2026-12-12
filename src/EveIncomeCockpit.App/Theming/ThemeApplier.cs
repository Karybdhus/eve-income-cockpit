using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;

namespace EveIncomeCockpit.App.Theming;

/// <summary>
/// Writes a theme into the application resources. Views only use these keys via DynamicResource,
/// so switching the theme updates every open view without a restart.
/// </summary>
public static class ThemeApplier
{
    /// <summary>The theme last applied, for content outside the window such as the login page in the browser.</summary>
    public static ThemePalette Current { get; private set; } = ThemeCatalog.Find(null);

    public static void Apply(Application application, ThemePalette theme)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(theme);

        Current = theme;
        var resources = application.Resources;

        resources["Brush.Background"] = new SolidColorBrush(theme.Background);
        resources["Brush.Sidebar"] = new SolidColorBrush(theme.Sidebar);
        resources["Brush.Panel"] = new SolidColorBrush(theme.Panel);
        resources["Brush.Line"] = new SolidColorBrush(theme.Line);
        resources["Brush.Text"] = new SolidColorBrush(theme.Text);
        resources["Brush.Strong"] = new SolidColorBrush(theme.Strong);
        resources["Brush.Muted"] = new SolidColorBrush(theme.Muted);
        resources["Brush.Accent"] = new SolidColorBrush(theme.Accent);
        resources["Brush.OnAccent"] = new SolidColorBrush(theme.OnAccent);
        resources["Brush.Positive"] = new SolidColorBrush(theme.Positive);
        resources["Brush.Warning"] = new SolidColorBrush(theme.Warning);
        resources["Brush.Negative"] = new SolidColorBrush(theme.Negative);
        resources["Radius.Card"] = theme.Radius;
        FluentControlColors.Apply(resources, theme);
        Charts.SeriesPalette.Use(theme.IsDark);

        // Fluent controls (inputs, scrollbars) follow the same light/dark base.
        application.RequestedThemeVariant = theme.IsDark ? ThemeVariant.Dark : ThemeVariant.Light;
    }
}
