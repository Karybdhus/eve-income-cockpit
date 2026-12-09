using Avalonia;
using Avalonia.Platform;
using Avalonia.Threading;

namespace EveIncomeCockpit.App.Theming;

/// <summary>
/// Applies the chosen theme. "Follow system" picks the dark or light theme from the operating system's setting and
/// switches along when that setting changes while the app runs.
/// </summary>
public sealed class ThemeFollower
{
    private readonly Application _application;
    private string _themeId = ThemeCatalog.DefaultId;

    public ThemeFollower(Application application)
    {
        _application = application;

        if (application.PlatformSettings is { } settings)
        {
            settings.ColorValuesChanged += (_, _) => Dispatcher.UIThread.Post(Apply);
        }
    }

    public void Use(string themeId)
    {
        _themeId = themeId;
        Apply();
    }

    private void Apply()
    {
        ThemeApplier.Apply(_application, ThemeCatalog.Resolve(_themeId, SystemIsDark()));
    }

    // Without a reported preference the dark default stays, as before this choice existed.
    private bool SystemIsDark()
    {
        return _application.PlatformSettings?.GetColorValues().ThemeVariant != PlatformThemeVariant.Light;
    }
}
