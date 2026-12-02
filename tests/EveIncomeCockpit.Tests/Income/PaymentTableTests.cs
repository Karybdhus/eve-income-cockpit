using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Tests.Storage;

using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Income;

public sealed class PaymentTableTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly ColumnLayoutStore _layout;

    public PaymentTableTests()
    {
        var clock = new FixedTimeProvider();
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _layout = new ColumnLayoutStore(new AppSettingsStore(_database.FilePath, clock));
    }

    [Fact]
    public void Only_the_rows_that_fit_on_the_screen_are_shown()
    {
        var table = Paged(45);

        table.FitRows(20);

        Assert.Equal(20, table.Rows.Count);
        Assert.Equal(45, table.TotalCount);
    }

    [Fact]
    public void Paging_walks_through_all_rows_and_stops_at_the_last_page()
    {
        var table = Paged(45);
        table.FitRows(20);

        table.NextPageCommand.Execute(null);
        table.NextPageCommand.Execute(null);

        Assert.Equal(5, table.Rows.Count);
        Assert.False(table.NextPageCommand.CanExecute(null));
        Assert.True(table.PreviousPageCommand.CanExecute(null));
    }

    [Fact]
    public void A_page_never_gets_smaller_than_ten_rows()
    {
        var table = Paged(45);

        table.FitRows(3);

        Assert.Equal(10, table.Rows.Count);
    }

    [Fact]
    public void Column_widths_are_remembered_per_table()
    {
        var table = new PaymentTableViewModel("income.payments", showSource: true, paged: true, _layout);

        table.SaveWidths([120, 90, 150, 200, 160]);

        Assert.Equal([120d, 90d, 150d, 200d, 160d], new PaymentTableViewModel("income.payments", true, true, _layout).SavedWidths());
        Assert.Empty(new PaymentTableViewModel("overview.recent", false, false, _layout).SavedWidths());
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private PaymentTableViewModel Paged(int count)
    {
        var table = new PaymentTableViewModel("test", showSource: false, paged: true, _layout);
        var rows = Enumerable.Range(1, count)
            .Select(id => Entry("bounty_prizes", 100m, id: id))
            .Select(entry => new PaymentRowViewModel(new ClassifiedEntry(entry, JournalClassifier.Classify(entry, Own), "Pilot")))
            .ToList();

        table.SetRows(rows);

        return table;
    }
}
