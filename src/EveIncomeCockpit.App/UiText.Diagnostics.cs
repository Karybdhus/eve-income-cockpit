namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the notice that reports an unexpected error and points to the error log.
/// </summary>
public static partial class UiText
{
    public static string UnexpectedError => T(
        "Ein unerwarteter Fehler ist aufgetreten. Die App läuft weiter; die Details stehen im Fehlerprotokoll. Bitte schick es mit, wenn du den Fehler meldest.",
        "An unexpected error occurred. The app keeps running; the details are in the error log. Please attach it when you report the error.");

    public static string OpenErrorLog => T("Fehlerprotokoll öffnen", "Open error log");

    public static string ErrorLog => T("Fehlerprotokoll", "Error log");

    public static string ErrorLogNote => T(
        "Unerwartete Fehler landen hier, eine Datei pro Tag, die letzten 14 Tage. Tokens und Codes sind unkenntlich gemacht.",
        "Unexpected errors are written here, one file per day, the last 14 days. Tokens and codes are masked.");
}
