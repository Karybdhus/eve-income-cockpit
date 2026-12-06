using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.App.ViewModels.Industry;

/// <summary>
/// The structure profile list and its form. Saving adds a revision; an empty factor keeps the profile as a planning
/// note that never prices a job.
/// </summary>
public sealed partial class StructureEditorViewModel : ObservableObject
{
    private readonly IndustryReport _report;
    private readonly Action _saved;
    private string _editingId = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<StructureProfileRowViewModel> _profiles = [];

    [ObservableProperty]
    private IReadOnlyList<FacilityChoice> _facilities = [];

    [ObservableProperty]
    private FacilityChoice? _facility;

    [ObservableProperty]
    private string _name = "";

    [ObservableProperty]
    private string _factorText = "";

    [ObservableProperty]
    private string _productsText = "";

    [ObservableProperty]
    private DateTime? _validFrom;

    [ObservableProperty]
    private bool _automatic = true;

    [ObservableProperty]
    private string _system = "";

    [ObservableProperty]
    private string _structureType = "";

    [ObservableProperty]
    private string _rigs = "";

    [ObservableProperty]
    private string _note = "";

    [ObservableProperty]
    private string _error = "";

    public StructureEditorViewModel(IndustryReport report, Action saved)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        _saved = saved;
    }

    public bool HasError => Error.Length > 0;

    public bool HasNoProfiles => Profiles.Count == 0;

    public void Load()
    {
        var facilities = _report.Facilities();
        var names = facilities.ToDictionary(facility => facility.FacilityId, facility => facility.Name);

        Facilities = facilities;
        Profiles = _report.Structures.Current()
            .Select(profile => new StructureProfileRowViewModel(profile, FacilityName(profile, names), _report.ProductNames(profile.ProductTypeIds)))
            .ToList();
        OnPropertyChanged(nameof(HasNoProfiles));
    }

    [RelayCommand]
    private void New()
    {
        Fill(null);
    }

    [RelayCommand]
    private void Edit(StructureProfileRowViewModel row)
    {
        Fill(row.Profile);
    }

    [RelayCommand]
    private void Archive(StructureProfileRowViewModel row)
    {
        _report.Structures.Archive(row.Profile.ProfileId);
        Fill(null);
        Reload();
    }

    [RelayCommand]
    private void Save()
    {
        if (Draft() is not { } draft)
        {
            return;
        }

        _report.Structures.Save(draft);
        Fill(null);
        Reload();
    }

    private StructureProfile? Draft()
    {
        var factor = FactorText.Trim().Length == 0 ? null : UiText.ParseFactor(FactorText);
        var (products, unknown) = _report.ResolveProducts(ProductsText);

        Error = true switch
        {
            _ when Name.Trim().Length == 0 => UiText.ProfileNameMissing,
            _ when FactorText.Trim().Length > 0 && (factor is null || !StructureProfile.IsValidFactor(factor.Value)) => UiText.ProfileFactorInvalid,
            _ when unknown.Count > 0 => UiText.UnknownProducts(unknown),
            _ => "",
        };
        OnPropertyChanged(nameof(HasError));

        if (HasError)
        {
            return null;
        }

        var from = ValidFrom is { } date ? new DateTimeOffset(date.Date, _report.Clock.LocalTimeZone.GetUtcOffset(date.Date)) : _report.Clock.GetUtcNow();

        return new StructureProfile(_editingId, 0, Name.Trim(), Facility?.FacilityId, factor, products, from, from)
        {
            Automatic = Automatic,
            Details = new StructureDetails(System.Trim(), StructureType.Trim(), Rigs.Trim(), Note.Trim()),
        };
    }

    private void Fill(StructureProfile? profile)
    {
        _editingId = profile?.ProfileId ?? string.Empty;
        Name = profile?.Name ?? "";
        Facility = Facilities.FirstOrDefault(choice => choice.FacilityId == profile?.FacilityId);
        FactorText = profile?.MaterialFactor is { } factor ? UiText.Factor(factor) : "";
        ProductsText = profile is null ? "" : _report.ProductNames(profile.ProductTypeIds);
        ValidFrom = profile?.ValidFrom.ToLocalTime().Date;
        Automatic = profile?.Automatic ?? true;
        System = profile?.Details.System ?? "";
        StructureType = profile?.Details.StructureType ?? "";
        Rigs = profile?.Details.Rigs ?? "";
        Note = profile?.Details.Note ?? "";
        Error = "";
        OnPropertyChanged(nameof(HasError));
    }

    private void Reload()
    {
        Load();
        _saved();
    }

    private static string FacilityName(StructureProfile profile, Dictionary<long, string> names)
    {
        return profile.FacilityId is { } id ? names.GetValueOrDefault(id, id.ToString(CultureInfo.InvariantCulture)) : "";
    }
}
