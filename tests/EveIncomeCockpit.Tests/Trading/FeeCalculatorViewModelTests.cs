using EveIncomeCockpit.App;
using EveIncomeCockpit.App.ViewModels.Trading;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Trading;

/// <summary>
/// The calculator card driven like a user. Alpha: Broker Relations 5, Advanced Broker Relations 4, Accounting 5,
/// Caldari State +2 and Caldari Navy +3, so Jita costs 1.38 % broker fee and 3.375 % tax. 100 units at 1,000 ISK.
/// </summary>
public sealed class FeeCalculatorViewModelTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly FeeBasisStore _store;
    private readonly FeeCalculatorViewModel _calculator;

    public FeeCalculatorViewModelTests()
    {
        var clock = new FixedTimeProvider();
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _store = new FeeBasisStore(_database.FilePath, clock);
        _store.Save("1", 5, 4, 5, new Dictionary<long, decimal> { [500001] = 2m, [1000035] = 3m });
        _store.SaveStationOwner(new StationOwner(60003760, 1000035, 500001));
        _calculator = new FeeCalculatorViewModel(_store, new Dictionary<long, string> { [1] = "Alpha" });
        _calculator.Quantity = 100m;
        _calculator.UnitPrice = 1_000m;
    }

    [Fact]
    public void Starts_collapsed_with_the_first_character_at_jita_selling_by_order()
    {
        Assert.False(_calculator.IsExpanded);
        Assert.Equal("Alpha", _calculator.SelectedCharacter!.Label);
        Assert.Equal(UiText.Isk(-1_380m), _calculator.BrokerFee);
        Assert.Equal(UiText.Isk(-3_375m), _calculator.SalesTax);
        Assert.Equal(UiText.Isk(95_245m), _calculator.Net);
    }

    [Fact]
    public void Every_action_changes_the_estimate()
    {
        _calculator.SelectedOperation = _calculator.Operations.Single(option => option.Value == FeeOperation.InstantSell);
        Assert.Equal(UiText.Isk(96_625m), _calculator.Net);

        _calculator.SelectedOperation = _calculator.Operations.Single(option => option.Value == FeeOperation.BuyOrder);
        Assert.Equal(UiText.Isk(-101_380m), _calculator.Net);

        _calculator.SelectedOperation = _calculator.Operations.Single(option => option.Value == FeeOperation.PriceChange);
        Assert.True(_calculator.IsPriceChange);
        _calculator.PreviousUnitPrice = 900m;
        Assert.Equal(UiText.Isk(-496.8m), _calculator.BrokerFee);
    }

    [Fact]
    public void A_structure_needs_the_owner_rate_and_adds_the_scc_surcharge()
    {
        _calculator.SelectedPlace = _calculator.Places.Single(option => option.Value is null);
        Assert.Equal(UiText.StructureRateMissing, _calculator.Hint);
        Assert.Equal("", _calculator.Net);

        _calculator.StructureOwnerPercent = 1m;
        Assert.Equal(UiText.Isk(-1_500m), _calculator.BrokerFee);
    }

    [Fact]
    public void A_hub_without_a_known_owner_and_a_missing_fee_basis_say_so_instead_of_assuming_zero()
    {
        _calculator.SelectedPlace = _calculator.Places.Single(option => option.Value == 60008494);
        Assert.Equal(UiText.StationOwnerMissing, _calculator.Hint);
        Assert.Equal("", _calculator.BrokerFee);

        using var other = new TemporaryDatabase();
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(new FixedTimeProvider())).Migrate(other.FilePath);
        var empty = new FeeCalculatorViewModel(new FeeBasisStore(other.FilePath, new FixedTimeProvider()), new Dictionary<long, string>());
        Assert.Equal(UiText.FeeBasisMissing, empty.Hint);
    }

    public void Dispose()
    {
        _database.Dispose();
    }
}
