namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// The sidebar entries in plan order. Modules that are not built yet show an honest placeholder.
/// </summary>
internal static class NavigationCatalog
{
    public static IReadOnlyList<NavigationItem> Create(AppServices services, ShellViewModel shell)
    {
        return
        [
            Placeholder("Übersicht", "Ü", "Kommt mit Modul 1 (Wallet & Einkommen)."),
            Placeholder("Einnahmen", "€", "Kommt mit Modul 1 (Wallet & Einkommen)."),
            Placeholder("Vermögen", "V", "Kommt mit Modul 2."),
            Placeholder("Verträge", "≡", "Kommt mit Modul 3."),
            Placeholder("Handel", "⇄", "Kommt mit Modul 5."),
            Placeholder("Industrie", "⚙", "Kommt mit Modul 6."),
            Placeholder("Sessions", "◷", "Kommt mit Modul 7."),
            Placeholder("PI", "◎", "Kommt mit Modul 9."),
            Placeholder("Corp", "◆", "Kommt mit Modul 8."),
            new NavigationItem("Charaktere", "☺", () => new CharactersPageViewModel(services)),
            new NavigationItem("Einstellungen", "⚑", () => new SettingsPageViewModel(shell)),
        ];
    }

    private static NavigationItem Placeholder(string title, string glyph, string note)
    {
        return new NavigationItem(title, glyph, () => new PlaceholderPageViewModel(title, note));
    }
}
