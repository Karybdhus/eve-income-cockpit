using System.Reflection;

using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.Tests.Localization;

[Collection(nameof(UiTextTests))]
[CollectionDefinition(nameof(UiTextTests), DisableParallelization = true)]
public sealed class UiTextTests : IDisposable
{
    // Terms that are deliberately the same in both languages.
    private static readonly HashSet<string> SharedTerms =
        [nameof(UiText.AppTitle), nameof(UiText.WindowTitle), nameof(UiText.AppShortTitle), nameof(UiText.Ratting), nameof(UiText.IncursionsPage), nameof(UiText.MiningPage), nameof(UiText.PlanetaryIndustryShort), nameof(UiText.CorporationShort), nameof(UiText.CorporationPage), nameof(UiText.SessionsPage), nameof(UiText.SessionName), nameof(UiText.Theme),
        nameof(UiText.ColumnRuns), nameof(UiText.ColumnMe), nameof(UiText.ColumnTe), nameof(UiText.BlueprintOriginalShort), nameof(UiText.BlueprintCopyShort),
        nameof(UiText.ColumnBlueprint), nameof(UiText.ProfileName), nameof(UiText.ProfileSystem), nameof(UiText.BuybackPage),
        nameof(UiText.ChartIsk), nameof(UiText.ColumnSystem), nameof(UiText.ColumnDivision), nameof(UiText.ColumnKills), nameof(UiText.LegendDropped),
        nameof(UiText.ColumnLp), nameof(UiText.ColumnIskPerLp), nameof(UiText.ColumnStoreIsk), nameof(UiText.ColumnCorporation), nameof(UiText.NoMarkup), nameof(UiText.NoCostBasis)];

    private readonly UiLanguage _before = UiText.Language;

    [Fact]
    public void Every_text_exists_in_german_and_english()
    {
        foreach (var property in TextProperties())
        {
            var german = Read(property, UiLanguage.German);
            var english = Read(property, UiLanguage.English);

            Assert.False(string.IsNullOrWhiteSpace(german), property.Name);
            Assert.False(string.IsNullOrWhiteSpace(english), property.Name);

            if (!SharedTerms.Contains(property.Name))
            {
                Assert.True(german != english, $"{property.Name} is not translated.");
            }
        }
    }

    [Fact]
    public void Every_module_has_a_name_in_both_languages()
    {
        foreach (var module in Enum.GetValues<DataModule>())
        {
            UiText.Language = UiLanguage.German;
            var german = UiText.ModuleName(module);
            UiText.Language = UiLanguage.English;
            var english = UiText.ModuleName(module);

            Assert.False(string.IsNullOrWhiteSpace(german), module.ToString());
            Assert.False(string.IsNullOrWhiteSpace(english), module.ToString());

            if (module is not (DataModule.Income or DataModule.Mining or DataModule.Corporation or DataModule.Incursions))
            {
                Assert.True(german != english, $"{module} is not translated.");
            }
        }
    }

    [Fact]
    public void Formatted_texts_follow_the_language()
    {
        UiText.Language = UiLanguage.English;
        var english = UiText.LoginSucceeded("Pilot");
        UiText.Language = UiLanguage.German;
        var german = UiText.LoginSucceeded("Pilot");

        Assert.Equal("Pilot is connected.", english);
        Assert.Equal("Pilot ist verbunden.", german);
    }

    // English is US English with the currency first; German keeps it after the amount.
    [Fact]
    public void Amounts_and_dates_follow_the_language()
    {
        var day = new DateTimeOffset(2026, 11, 24, 18, 34, 0, TimeSpan.Zero);
        UiText.Language = UiLanguage.English;
        var english = (UiText.Isk(1_234_567m), UiText.Isk(-125m), UiText.Date(day));
        UiText.Language = UiLanguage.German;
        var german = (UiText.Isk(1_234_567m), UiText.Isk(-125m), UiText.Date(day));

        Assert.Equal(("ISK 1,234,567", "ISK -125.00", "11/24/2026"), english);
        Assert.Equal(("1.234.567 ISK", "-125,00 ISK", "24.11.2026"), german);
    }

    [Theory]
    [InlineData("de-DE", UiLanguage.German)]
    [InlineData("de-AT", UiLanguage.German)]
    [InlineData("en-US", UiLanguage.English)]
    [InlineData("fr-FR", UiLanguage.English)]
    public void Without_a_choice_the_system_language_decides(string culture, UiLanguage expected)
    {
        Assert.Equal(expected, UiLanguages.FromSystem(System.Globalization.CultureInfo.GetCultureInfo(culture)));
    }

    public void Dispose()
    {
        UiText.Language = _before;
    }

    private static IEnumerable<PropertyInfo> TextProperties()
    {
        return typeof(UiText).GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(property => property.PropertyType == typeof(string));
    }

    private static string? Read(PropertyInfo property, UiLanguage language)
    {
        UiText.Language = language;

        return (string?)property.GetValue(null);
    }
}
