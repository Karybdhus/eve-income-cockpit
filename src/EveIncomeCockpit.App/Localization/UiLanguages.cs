using System.Globalization;

namespace EveIncomeCockpit.App.Localization;

/// <summary>
/// Conversion between the stored setting, the system default and the culture used for numbers and dates. English
/// means US English, as apps usually assume.
/// </summary>
public static class UiLanguages
{
    public static UiLanguage FromSystem(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        return culture.TwoLetterISOLanguageName == "de" ? UiLanguage.German : UiLanguage.English;
    }

    public static string Code(UiLanguage language)
    {
        return language == UiLanguage.English ? "en" : "de";
    }

    public static UiLanguage? FromCode(string? code)
    {
        return code switch
        {
            "de" => UiLanguage.German,
            "en" => UiLanguage.English,
            _ => null,
        };
    }

    public static CultureInfo Culture(UiLanguage language)
    {
        return CultureInfo.GetCultureInfo(language == UiLanguage.English ? "en-US" : "de-DE");
    }

    public static string DisplayName(UiLanguage language)
    {
        return language == UiLanguage.English ? "English" : "Deutsch";
    }
}
