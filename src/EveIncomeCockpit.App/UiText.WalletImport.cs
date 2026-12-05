using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the wallet export import in the settings.
/// </summary>
public static partial class UiText
{
    public static string WalletImport => T("Wallet-Historie importieren", "Import wallet history");
    public static string WalletImportHint => T(
        "CCP gibt Journal und Transaktionen nur 30 Tage zurück. Ältere Daten kommen aus Exporten, etwa von EVE Tycoon (Dateien „<Charakter-ID>-journal.csv“ und „<Charakter-ID>-transactions.csv“). Ältere Verträge kommen aus einem Archiv „<Charakter-ID>-contracts.json“ im ESI-Format. Bereits Bekanntes bleibt unverändert.",
        "CCP returns journal and transactions for 30 days only. Older data comes from exports, for example from EVE Tycoon (files \"<character id>-journal.csv\" and \"<character id>-transactions.csv\"). Older contracts come from an archive \"<character id>-contracts.json\" in ESI format. Known entries stay unchanged.");
    public static string ChooseWalletExports => T("Exportdateien wählen …", "Choose export files …");

    public static string WalletImported(WalletImportResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var kind = result.Kind switch
        {
            WalletImportKind.Journal => T("Journal", "journal"),
            WalletImportKind.Transactions => T("Transaktionen", "transactions"),
            _ => T("Verträge", "contracts"),
        };

        return T(
            $"{result.CharacterName}, {kind}: {Quantity(result.Read)} gelesen, {Quantity(result.Added)} neu.",
            $"{result.CharacterName}, {kind}: {Quantity(result.Read)} read, {Quantity(result.Added)} new.");
    }

    public static string WalletImportFailed(string fileName, string reason)
    {
        return T($"{fileName}: nicht importiert. {reason}", $"{fileName}: not imported. {reason}");
    }
}
