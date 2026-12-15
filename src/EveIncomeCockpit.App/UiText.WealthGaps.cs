using EveIncomeCockpit.App.Overview;
using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the overview hints on unknown wealth.
/// </summary>
public static partial class UiText
{
    public static string OpenCharacters => T("Charaktere öffnen", "Open characters");

    public static string OpenSyncPage => T("Sync öffnen", "Open sync");

    public static string HintWealthGap(string character, IReadOnlyList<WealthPart> parts, WealthGapCause cause)
    {
        ArgumentNullException.ThrowIfNull(parts);

        var missing = string.Join(", ", parts.Select(WealthPartName));

        return cause switch
        {
            WealthGapCause.ModuleOff => T($"Vermögen von {character} nicht abgerufen: das Modul Vermögen ist aus.",
                $"Wealth of {character} not fetched: the assets module is off."),
            WealthGapCause.LoggedOut => T($"Vermögen von {character} nicht abgerufen: der Charakter ist abgemeldet.",
                $"Wealth of {character} not fetched: the character is logged out."),
            WealthGapCause.MissingPermission => T($"Vermögen von {character} nicht abgerufen: Berechtigung fehlt für {missing}.",
                $"Wealth of {character} not fetched: permission missing for {missing}."),
            _ => T($"Vermögen von {character} nicht abgerufen: {missing} beim letzten Sync nicht frisch gelesen. Ein neuer Sync behebt das.",
                $"Wealth of {character} not fetched: {missing} not freshly read at the last sync. A new sync fixes it."),
        };
    }

    public static string WealthPartName(WealthPart part)
    {
        return part switch
        {
            WealthPart.Wallet => T("Wallet", "wallet"),
            WealthPart.Assets => T("Gegenstände", "items"),
            WealthPart.BuyOrders => T("Kaufaufträge", "buy orders"),
            _ => T("Verkaufsaufträge", "sell orders"),
        };
    }
}
