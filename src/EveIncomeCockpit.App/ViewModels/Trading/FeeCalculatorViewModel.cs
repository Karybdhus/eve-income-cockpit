using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Trading;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// The fee calculator card: estimates broker fee, sales tax and net ISK of a planned market action for one
/// character at a trade hub or a player structure. Collapsed until opened; an estimate, never booked anywhere.
/// </summary>
public sealed partial class FeeCalculatorViewModel : ViewModelBase
{
    // The SCC surcharge every player structure adds to the owner's broker fee.
    private const decimal StructureSurcharge = 0.005m;

    private readonly FeeBasisStore _store;
    private readonly IReadOnlyDictionary<long, string> _names;
    private IReadOnlyDictionary<long, FeeBasis> _bases = new Dictionary<long, FeeBasis>();
    private IReadOnlyDictionary<long, StationOwner> _owners = new Dictionary<long, StationOwner>();

    [ObservableProperty]
    private bool _isExpanded;

    [ObservableProperty]
    private IReadOnlyList<CalculatorOption<long>> _characters = [];

    [ObservableProperty]
    private CalculatorOption<long>? _selectedCharacter;

    [ObservableProperty]
    private CalculatorOption<long?> _selectedPlace;

    [ObservableProperty]
    private CalculatorOption<FeeOperation> _selectedOperation;

    [ObservableProperty]
    private decimal? _structureOwnerPercent;

    [ObservableProperty]
    private decimal? _quantity = 1m;

    [ObservableProperty]
    private decimal? _unitPrice;

    [ObservableProperty]
    private decimal? _previousUnitPrice;

    [ObservableProperty]
    private string _brokerFee = "";

    [ObservableProperty]
    private string _salesTax = "";

    [ObservableProperty]
    private string _net = "";

    [ObservableProperty]
    private string _rates = "";

    [ObservableProperty]
    private string _hint = "";

    public FeeCalculatorViewModel(FeeBasisStore store, IReadOnlyDictionary<long, string> characterNames)
    {
        _store = store;
        _names = characterNames;
        Places = [.. StationOwnerSource.TradeHubs.Select(hub => new CalculatorOption<long?>(UiText.TradeHubName(hub), hub)), new(UiText.PlayerStructure, null)];
        Operations = [.. Enum.GetValues<FeeOperation>().Select(operation => new CalculatorOption<FeeOperation>(UiText.FeeOperationName(operation), operation))];
        _selectedPlace = Places[0];
        _selectedOperation = Operations[0];
        Reload();
    }

    public IReadOnlyList<CalculatorOption<long?>> Places { get; }

    public IReadOnlyList<CalculatorOption<FeeOperation>> Operations { get; }

    public bool IsStructure => SelectedPlace.Value is null;

    public bool IsPriceChange => SelectedOperation.Value == FeeOperation.PriceChange;

    /// <summary>Reads the stored fee bases again, e.g. after a sync.</summary>
    public void Reload()
    {
        _bases = _store.All();
        _owners = _store.StationOwners();
        var selected = SelectedCharacter?.Value;
        Characters = _bases.Keys
            .Select(id => new CalculatorOption<long>(_names.GetValueOrDefault(id) ?? id.ToString(CultureInfo.InvariantCulture), id))
            .OrderBy(option => option.Label, StringComparer.CurrentCulture)
            .ToList();
        SelectedCharacter = Characters.FirstOrDefault(option => option.Value == selected) ?? (Characters.Count > 0 ? Characters[0] : null);
        Calculate();
    }

    partial void OnSelectedCharacterChanged(CalculatorOption<long>? value) => Calculate();

    partial void OnSelectedPlaceChanged(CalculatorOption<long?> value)
    {
        OnPropertyChanged(nameof(IsStructure));
        Calculate();
    }

    partial void OnSelectedOperationChanged(CalculatorOption<FeeOperation> value)
    {
        OnPropertyChanged(nameof(IsPriceChange));
        Calculate();
    }

    partial void OnStructureOwnerPercentChanged(decimal? value) => Calculate();

    partial void OnQuantityChanged(decimal? value) => Calculate();

    partial void OnUnitPriceChanged(decimal? value) => Calculate();

    partial void OnPreviousUnitPriceChanged(decimal? value) => Calculate();

    private void Calculate()
    {
        var rates = CurrentRates();
        Hint = rates is null ? MissingInput() : "";
        Rates = rates is null ? "" : UiText.FeeRatesText(rates);

        if (rates is null || Quantity is not > 0m || UnitPrice is not > 0m)
        {
            BrokerFee = SalesTax = Net = "";
            return;
        }

        var estimate = FeeCalculator.Estimate(SelectedOperation.Value, rates, (long)Quantity.Value, UnitPrice.Value, PreviousUnitPrice ?? 0m);
        BrokerFee = UiText.Isk(-estimate.BrokerFee);
        SalesTax = UiText.Isk(-estimate.SalesTax);
        Net = UiText.Isk(estimate.Net);
    }

    // Unknown inputs make the estimate unknown; nothing is assumed as 0.
    private FeeRates? CurrentRates()
    {
        if (SelectedCharacter is null || !_bases.TryGetValue(SelectedCharacter.Value, out var basis))
        {
            return null;
        }

        if (SelectedPlace.Value is not { } station)
        {
            return StructureOwnerPercent is { } owner and >= 0m
                ? new FeeRates(owner / 100m + StructureSurcharge, basis.SalesTaxRate, basis.RelistDiscount)
                : null;
        }

        return _owners.TryGetValue(station, out var stationOwner)
            ? new FeeRates(basis.NpcBrokerRate(stationOwner), basis.SalesTaxRate, basis.RelistDiscount)
            : null;
    }

    private string MissingInput()
    {
        if (Characters.Count == 0)
        {
            return UiText.FeeBasisMissing;
        }

        return IsStructure ? UiText.StructureRateMissing : UiText.StationOwnerMissing;
    }
}
