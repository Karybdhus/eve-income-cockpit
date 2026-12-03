using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Provenance;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Wallet;

public sealed class WalletExportImportTests : IDisposable
{
    private const string JournalHeader =
        "date,id,amount,balance,context_id,context_id_type,description,first_party_id,reason,ref_type,second_party_id,tax,tax_receiver_id";

    private const string TransactionHeader =
        "date,transaction_id,client_id,is_buy,is_personal,journal_ref_id,location_id,quantity,type_id,unit_price";

    private readonly TemporaryDatabase _database = new();
    private readonly WalletStore _wallet;
    private readonly WalletExportImport _import;

    public WalletExportImportTests()
    {
        var clock = TimeProvider.System;
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + "VALUES ('2124751734', 'Sukken', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");
        _wallet = new WalletStore(_database.FilePath);
        _import = new WalletExportImport(_wallet, new CharacterStore(_database.FilePath, clock));
    }

    [Fact]
    public void A_journal_export_keeps_quoted_reasons_and_exponent_balances_and_a_second_import_adds_nothing()
    {
        var path = Write("2124751734-journal.csv", JournalHeader,
            "1792097500,26154446712,89890.0,5.9354643663E7,30001400,system_id,Sukken got bounty prizes,1000125,\"10993: 2,10995: 6\",bounty_prizes,2124751734,11110.0,1000045",
            "1796312185,26342639394,-14836.5,5.53716765415E7,,,Sales tax paid to the SCC,2124751734,,transaction_tax,1000132,,");

        var first = _import.Import(path);
        var second = _import.Import(path);

        Assert.Equal(new WalletImportResult("Sukken", WalletImportKind.Journal, 2, 2), first);
        Assert.Equal(0, second.Added);
        var bounty = _wallet.Journal(DateTimeOffset.MinValue, DateTimeOffset.MaxValue).Single(entry => entry.RefType == "bounty_prizes");
        Assert.Equal("10993: 2,10995: 6", bounty.Reason);
        Assert.Equal(59_354_643.663m, bounty.Balance);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1792097500), bounty.Date);
        Assert.Equal(2124751734, bounty.OwnerCharacterId);
    }

    [Fact]
    public void A_transaction_export_is_read_by_column_name()
    {
        var path = Write("abc-2124751734-transactions.csv", TransactionHeader,
            "1796314382,6928532208,2117866931,true,true,26342743436,60003760,1,8007,4202.0");

        Assert.Equal(1, _import.Import(path).Added);
        var row = Assert.Single(new ProvenanceSourceStore(_database.FilePath).Transactions());
        Assert.True(row.IsBuy);
        Assert.Equal(4202m, row.UnitPrice);
    }

    [Fact]
    public void A_foreign_character_or_a_broken_line_rejects_the_whole_file()
    {
        var foreign = Write("90000001-journal.csv", JournalHeader, "1796312185,1,-1.0,,,,x,1,,transaction_tax,2,,");
        var broken = Write("2124751734-transactions.csv", TransactionHeader,
            "1796314382,1,2,true,true,3,60003760,1,8007,4202.0",
            "1796314382,2,2,maybe,true,3,60003760,1,8007,4202.0");

        Assert.Throws<SyncImportException>(() => _import.Import(foreign));
        Assert.Throws<SyncImportException>(() => _import.Import(broken));
        Assert.Empty(new ProvenanceSourceStore(_database.FilePath).Transactions());
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private string Write(string name, params string[] lines)
    {
        var path = Path.Combine(_database.Folder, name);
        File.WriteAllLines(path, lines);

        return path;
    }
}
