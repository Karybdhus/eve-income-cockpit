using EveIncomeCockpit.Core.Sessions;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the sessions page.
/// </summary>
public static partial class UiText
{
    public static string SessionsPage => "Sessions";
    public static string NewSession => T("Neue Session", "New session");
    public static string SessionName => T("Name", "Name");
    public static string SessionNameHint => T("z. B. Haven-Runde", "e.g. Haven run");
    public static string StartSession => T("Starten", "Start");
    public static string EndSession => T("Beenden", "End");
    public static string DeleteSession => T("Löschen", "Delete");
    public static string EnterSession => T("Nachtragen", "Enter afterwards");
    public static string StartNowLabel => T("Jetzt", "Now");
    public static string StartNowHint => T("Startet mit den gewählten Charakteren ab jetzt; beenden in der Liste darunter.", "Starts now with the chosen characters; end it in the list below.");
    public static string EnterAfterwardsLabel => T("Nachträglich", "Afterwards");
    public static string SessionDay => T("Tag", "Day");
    public static string SessionFrom => T("von (HH:MM)", "from (HH:MM)");
    public static string SessionTo => T("bis (HH:MM)", "to (HH:MM)");
    public static string RunningSessions => T("Laufende Sessions", "Running sessions");
    public static string FinishedSessions => T("Beendete Sessions", "Finished sessions");
    public static string NoSessions => T("Noch keine beendete Session.", "No finished session yet.");
    public static string SessionsNote => T(
        "Zählt Kopfgelder (nach Steuer), die den gewählten Charakteren im Zeitfenster gezahlt wurden. CCP zahlt alle 20 Minuten: das Ende einer Session kann eine letzte Zahlung verpassen. ESS-Auszahlungen kommen verspätet und zählen nicht zur Session.",
        "Counts bounties (after tax) paid to the chosen characters inside the window. CCP pays every 20 minutes: the end of a session may miss a last payment. ESS payouts arrive late and do not count for the session.");
    public static string InvalidSessionTime => T("Zeit bitte als HH:MM eingeben.", "Please enter the time as HH:MM.");

    public static string SessionProblemText(SessionProblem problem)
    {
        return problem switch
        {
            SessionProblem.NoCharacters => T("Mindestens einen Charakter wählen.", "Choose at least one character."),
            SessionProblem.InvalidWindow => T("Das Zeitfenster muss in der Vergangenheit liegen und nach dem Start enden.", "The window must lie in the past and end after it starts."),
            _ => T("Ein gewählter Charakter ist in dieser Zeit schon in einer anderen Session.", "A chosen character is already in another session at that time."),
        };
    }

    public static string SessionSummary(TimeSpan duration, int characters, int payments)
    {
        return T($"{Duration(duration)} · {characters} Charaktere · {payments} Kopfgeldzahlungen", $"{Duration(duration)} · {characters} characters · {payments} bounty payments");
    }

    public static string SessionPerHour(decimal? perHour, decimal? perCharacterHour)
    {
        return perHour is { } hour
            ? T($"{ShortIsk(hour)}/h · {ShortIsk(perCharacterHour ?? 0m)} je Charakterstunde", $"{ShortIsk(hour)}/h · {ShortIsk(perCharacterHour ?? 0m)} per character hour")
            : NotFetched;
    }

    public static string EssInWindow(decimal ess)
    {
        return ess > 0m ? T($"ESS im Fenster {ShortIsk(ess)} (nicht gezählt)", $"ESS in window {ShortIsk(ess)} (not counted)") : "";
    }
}
