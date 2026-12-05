using System.Globalization;
using System.Text.RegularExpressions;

using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// Imports wallet exports (journal or transactions, one character per file) that reach further back than
/// ESI's 30 days. The character comes from the file name, as EVE Tycoon names its exports, and must be one of
/// the user's own. Contract archives ("&lt;character id&gt;-contracts.json") fill in contracts ESI no longer lists.
/// Entries already stored stay untouched, so importing twice changes nothing.
/// </summary>
public sealed partial class WalletExportImport(WalletStore wallet, ContractStore contracts, CharacterStore characters)
{
    public WalletImportResult Import(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var characterId = CharacterOf(path);

        if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            var archived = EsiContractJson.ParseArchive(File.ReadAllText(path));

            return new WalletImportResult(characterId.Name, WalletImportKind.Contracts, archived.Count, contracts.ImportArchived(characterId.Id, archived));
        }

        using var reader = new StreamReader(path);
        var table = CsvTable.Read(reader);
        var owner = long.Parse(characterId.Id, CultureInfo.InvariantCulture);

        if (WalletCsv.IsJournal(table))
        {
            var entries = WalletCsv.Journal(table, owner);

            return new WalletImportResult(characterId.Name, WalletImportKind.Journal, entries.Count, wallet.SaveJournal(entries));
        }

        if (WalletCsv.IsTransactions(table))
        {
            var transactions = WalletCsv.Transactions(table, owner);

            return new WalletImportResult(characterId.Name, WalletImportKind.Transactions, transactions.Count, wallet.SaveTransactions(transactions));
        }

        throw new SyncImportException("The file is neither a wallet journal nor a transaction export.");
    }

    private (string Id, string Name) CharacterOf(string path)
    {
        var match = CharacterInName().Match(Path.GetFileName(path));
        var character = match.Success ? characters.List().FirstOrDefault(known => known.CharacterId == match.Groups[1].Value) : null;

        return character is null
            ? throw new SyncImportException("The file name does not name one of your characters (expected <character id>-journal.csv, -transactions.csv or -contracts.json).")
            : (character.CharacterId, character.Name);
    }

    [GeneratedRegex(@"(\d{5,})-(?:(?:journal|transactions)(?: \(\d+\))?\.csv|contracts(?: \(\d+\))?\.json)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CharacterInName();
}
