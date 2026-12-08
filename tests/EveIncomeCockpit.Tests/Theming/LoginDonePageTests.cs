using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Theming;

namespace EveIncomeCockpit.Tests.Theming;

[Collection(nameof(Localization.UiTextTests))]
public sealed class LoginDonePageTests : IDisposable
{
    private readonly UiLanguage _before = UiText.Language;

    [Fact]
    public void The_page_uses_the_theme_colours_and_the_app_language()
    {
        var theme = ThemeCatalog.All[0];
        UiText.Language = UiLanguage.German;

        var page = LoginDonePage.Html(theme);

        Assert.Contains($"#{theme.Background.R:X2}{theme.Background.G:X2}{theme.Background.B:X2}", page, StringComparison.Ordinal);
        Assert.Contains($"#{theme.Accent.R:X2}{theme.Accent.G:X2}{theme.Accent.B:X2}", page, StringComparison.Ordinal);
        Assert.Contains("Anmeldung abgeschlossen", page, StringComparison.Ordinal);
        Assert.Contains("lang=\"de\"", page, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        UiText.Language = _before;
    }
}
