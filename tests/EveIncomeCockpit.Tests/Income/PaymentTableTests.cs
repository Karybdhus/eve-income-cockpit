using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels;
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
    public void Sorting_orders_every_page_and_survives_new_data()
    {
        var table = Paged(45);
        table.FitRows(20);
        table.NextPageCommand.Execute(null);

        table.SortBy(new TableSort(nameof(PaymentRowViewModel.AmountValue), Descending: true));

        Assert.Equal(0, table.Page);
        Assert.Equal(45m, table.Rows[0].AmountValue);
        table.NextPageCommand.Execute(null);
        Assert.Equal(25m, table.Rows[0].AmountValue);

        table.SetRows(Rows(45));
        Assert.Equal(45m, table.Rows[0].AmountValue);
    }

    [Fact]
    public void Texts_sort_in_the_user_culture_and_unknown_values_first()
    {
        var sorted = new TableSort(nameof(Sample.Name), Descending: false).Apply<Sample>([new("beta"), new(null), new("Alpha")]);

        Assert.Equal([null, "Alpha", "beta"], sorted.Select(sample => sample.Name));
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
        table.SetRows(Rows(count));

        return table;
    }

    private static List<PaymentRowViewModel> Rows(int count)
    {
        return Enumerable.Range(1, count)
            .Select(id => Entry("bounty_prizes", id, id: id))
            .Select(entry => new PaymentRowViewModel(new ClassifiedEntry(entry, JournalClassifier.Classify(entry, Own), "Pilot")))
            .ToList();
    }

    public sealed record Sample(string? Name);
}
