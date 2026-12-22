using EveIncomeCockpit.Core.Sync;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the sync page and the progress in the header.
/// </summary>
public static partial class UiText
{
    public static string Sync => T("Synchronisierung", "Sync");
    public static string SyncDetails => T("Abrufdetails", "Sync details");
    public static string SyncRunTab => T("Aktueller Lauf", "Current run");
    public static string SyncSourcesTab => T("Datenstand", "Data state");
    public static string SyncHistoryTab => T("Verlauf", "History");
    public static string NoSyncYet => T("Noch keine Synchronisierung.", "No sync yet.");
    public static string NothingRunning => T("Kein Abruf aktiv.", "No request running.");
    public static string ColumnDataSource => T("Quelle", "Source");
    public static string ColumnLastSuccess => T("Letzter Erfolg", "Last success");
    public static string ColumnLastAttempt => T("Letzter Versuch", "Last attempt");
    public static string Never => T("nie", "never");
    public static string NewerRuns => T("Neuere Läufe", "Newer runs");
    public static string OlderRuns => T("Ältere Läufe", "Older runs");
    public static string AllCharacters => T("Alle Charaktere", "All characters");
    public static string SearchSyncResult => T("Quelle, Status oder Meldung suchen", "Search source, status or message");
    public static string SyncProblemsOnly => T("Nur Probleme", "Problems only");
    public static string SyncFailedOnly => T("Fehlgeschlagen", "Failed");
    public static string SyncWaitingOnly => T("Wartet auf neuen Versuch", "Waiting for a retry");
    public static string SyncSucceededOnly => T("Erfolgreich", "Succeeded");
    public static string SyncScopeMissingOnly => T("Nicht freigegeben", "Not permitted");
    public static string SyncOpenOnly => T("Offen oder läuft", "Open or running");
    public static string ResetFilter => T("Filter zurücksetzen", "Reset filter");

    public static string SyncProgressShort(SyncProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        return T($"{progress.Done} von {progress.Total} Quellen abgerufen", $"{progress.Done} of {progress.Total} sources fetched");
    }

    public static string SyncCounts(SyncProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        return T(
            $"{progress.Succeeded} erfolgreich · {progress.Failed} Fehler · {progress.Waiting} warten · {progress.ScopeMissing} ohne Freigabe · {progress.Open + progress.Running} offen",
            $"{progress.Succeeded} succeeded · {progress.Failed} failed · {progress.Waiting} waiting · {progress.ScopeMissing} without permission · {progress.Open + progress.Running} open");
    }

    public static string SyncFilterSummary(int shown, int total)
    {
        return shown == 0
            ? T("Kein Eintrag passt zum Filter.", "No entry matches the filter.")
            : T($"{shown} von {total} Einträgen", $"{shown} of {total} entries");
    }

    public static string SyncRunState(bool running, DateTimeOffset? finishedAt, SyncProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        if (running)
        {
            return T("Läuft", "Running");
        }

        if (finishedAt is null)
        {
            return progress.Waiting > 0 ? T("Wartet auf neuen Versuch", "Waiting for a retry") : T("Unterbrochen", "Interrupted");
        }

        return progress.Failed > 0 ? T("Abgeschlossen mit Fehlern", "Finished with errors") : T("Abgeschlossen", "Finished");
    }

    public static string SyncTimes(DateTimeOffset started, DateTimeOffset? finished, DateTimeOffset now)
    {
        var end = finished is { } time ? Format(time, "g") : T("offen", "open");
        var duration = Duration((finished ?? now) - started);

        return T($"Beginn {Format(started, "g")} · Ende {end} · Dauer {duration}", $"Start {Format(started, "g")} · end {end} · duration {duration}");
    }

    public static string Duration(TimeSpan span)
    {
        return span.TotalMinutes < 1
            ? $"{Math.Max(0, (int)span.TotalSeconds)} s"
            : span.TotalHours < 1 ? $"{(int)span.TotalMinutes} min {span.Seconds} s" : $"{(int)span.TotalHours} h {span.Minutes} min";
    }

    public static string CharacterSyncSummary(string name, SyncProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        var problems = progress.Failed + progress.Waiting;

        return problems == 0
            ? T($"{name} · {progress.Succeeded} von {progress.Total} erfolgreich", $"{name} · {progress.Succeeded} of {progress.Total} succeeded")
            : problems == 1
                ? T($"{name} · {progress.Succeeded} von {progress.Total} erfolgreich · 1 Problem", $"{name} · {progress.Succeeded} of {progress.Total} succeeded · 1 problem")
                : T($"{name} · {progress.Succeeded} von {progress.Total} erfolgreich · {problems} Probleme", $"{name} · {progress.Succeeded} of {progress.Total} succeeded · {problems} problems");
    }

    public static string StepStatus(SyncStepStatus status, string? errorKind, DateTimeOffset? retryAt)
    {
        var text = status switch
        {
            SyncStepStatus.Pending => T("Ausstehend", "Pending"),
            SyncStepStatus.Running => T("Läuft", "Running"),
            SyncStepStatus.Success => T("Erfolgreich", "Succeeded"),
            SyncStepStatus.Partial => T("Teilweise", "Partial"),
            SyncStepStatus.Interrupted => T("Unterbrochen", "Interrupted"),
            SyncStepStatus.ScopeMissing => T("Nicht freigegeben", "Not permitted"),
            SyncStepStatus.AuthorizationMissing => T("Verbindung fehlt, bitte neu anmelden", "Connection missing, please log in again"),
            _ => ErrorKindName(errorKind),
        };

        return retryAt is { } retry && status == SyncStepStatus.Error
            ? text + T($" · neuer Versuch ab {Format(retry, "t")}", $" · retry from {Format(retry, "t")}")
            : text;
    }

    public static string SourceName(string sourceId)
    {
        ArgumentNullException.ThrowIfNull(sourceId);

        return sourceId switch
        {
            "wallet-balance" => T("Wallet-Stand", "Wallet balance"),
            "wallet-journal" => T("Wallet-Journal", "Wallet journal"),
            "wallet-transactions" => T("Markttransaktionen", "Market transactions"),
            "transaction-item-types" => T("Itemnamen der Transaktionen", "Item names of transactions"),
            "bounty-npc-types" => T("NPC-Namen der Kopfgelder", "NPC names of bounties"),
            "skill-types" => T("Namen gekaufter Skills", "Names of bought skills"),
            "contracts" => T("Verträge", "Contracts"),
            "contract-item-types" => T("Itemnamen der Verträge", "Item names of contracts"),
            "industry-jobs" => T("Industriejobs", "Industry jobs"),
            "blueprints" => "Blueprints",
            "industry-item-types" => T("Itemnamen der Industrie", "Item names of industry"),
            "assets" => "Assets",
            "market-orders" => T("Marktaufträge", "Market orders"),
            "market-order-history" => T("Auftragshistorie", "Order history"),
            "fee-basis" => T("Gebührenbasis", "Fee basis"),
            "station-owners" => T("Stationsbetreiber", "Station owners"),
            "item-types" => T("Itemnamen", "Item names"),
            "location-names" => T("Standortnamen", "Location names"),
            "structure-names" => T("Strukturnamen", "Structure names"),
            "jita-prices" => T("Jita-Preise", "Jita prices"),
            "mining-prices" => T("Jita-Preise der Erze", "Jita prices of ores"),
            "colony-prices" => T("Jita-Preise der PI-Waren", "Jita prices of PI goods"),
            "wealth-snapshot" => T("Vermögensstand", "Wealth snapshot"),
            "buyback-prices" => T("Jita-Preise der Buyback-Verträge", "Jita prices of buyback contracts"),
            "buyback-appraisals" => T("Janice-Bewertungen der Buyback-Verträge", "Janice appraisals of buyback contracts"),
            "mining-ledger" => T("Mining-Ledger", "Mining ledger"),
            "mining-item-types" => T("Itemnamen des Minings", "Item names of mining"),
            "mining-system-names" => T("Systemnamen des Minings", "System names of mining"),
            "loyalty-points" => T("LP-Stände", "Loyalty point balances"),
            "loyalty-offers" => T("LP-Store-Angebote", "LP store offers"),
            "loyalty-item-types" => T("Itemnamen der LP-Stores", "Item names of LP stores"),
            "colonies" => T("PI-Kolonien", "PI colonies"),
            "colony-item-types" => T("Itemnamen der PI", "Item names of PI"),
            "colony-names" => T("Planetennamen der PI", "Planet names of PI"),
            "corporation" => T("Corporation", "Corporation"),
            "corporation-contracts" => T("Corp-Verträge", "Corporation contracts"),
            "corporation-contract-item-types" => T("Itemnamen der Corp-Verträge", "Item names of corporation contracts"),
            "corporation-buyback-prices" => T("Jita-Preise der Corp-Buybacks", "Jita prices of corporation buybacks"),
            "corporation-buyback-appraisals" => T("Janice-Bewertungen der Corp-Buybacks", "Janice appraisals of corporation buybacks"),
            _ => sourceId,
        };
    }

    private static string ErrorKindName(string? errorKind)
    {
        return errorKind switch
        {
            "RateLimited" => T("ESI-Limit erreicht", "ESI limit reached"),
            "LocalPause" => T("Pause zum Schutz der ESI-Limits", "Paused to protect the ESI limits"),
            "Unavailable" => T("EVE-Daten vorübergehend nicht erreichbar", "EVE data temporarily unavailable"),
            "Timeout" => T("Zeitüberschreitung", "Timeout"),
            "NetworkError" => T("Netzwerkfehler", "Network error"),
            "InconsistentPages" => T("ESI-Seiten aus verschiedenen Datenständen", "ESI pages from different data versions"),
            "ImportError" => T("Daten von ESI ungültig", "ESI data invalid"),
            "UnknownSource" => T("Quelle gibt es nicht mehr", "Source no longer exists"),
            "Authorization" => T("Anmeldung abgelaufen", "Login expired"),
            "SsoUnavailable" => T("EVE-Login vorübergehend nicht erreichbar", "EVE login temporarily unavailable"),
            "Unexpected" => T("Unerwarteter Fehler, siehe Fehlerprotokoll", "Unexpected error, see the error log"),
            _ => T("Abruf fehlgeschlagen", "Request failed"),
        };
    }
}
