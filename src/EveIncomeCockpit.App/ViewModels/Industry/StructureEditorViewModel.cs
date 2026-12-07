using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.App.ViewModels.Industry;

/// <summary>
/// The structure profile list and its form. Choosing a facility fills in name, type and system from CCP's structure
/// data; with the chosen rig they suggest the factor, which the user may still change. Saving adds a revision; an empty
/// factor keeps the profile as a planning note that never prices a job.
/// </summary>
public sealed partial class StructureEditorViewModel : ObservableObject
{
    private readonly IndustryReport _report;
    private readonly Action _saved;
    private string _editingId = string.Empty;
    private bool _filling;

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
    private RigChoice _rig;

    [ObservableProperty]
    private string _factorBasis = "";

    [ObservableProperty]
    private string _note = "";

    [ObservableProperty]
    private string _error = "";

    public StructureEditorViewModel(IndustryReport report, Action saved)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        _saved = saved;
        RigChoices = Enum.GetValues<RigTier>().Select(tier => new RigChoice(tier, UiText.RigLabel(tier))).ToList();
        _rig = RigChoices[0];
    }

    public IReadOnlyList<RigChoice> RigChoices { get; }

    public bool HasFactorBasis => FactorBasis.Length > 0;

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
            Rig = Rig.Tier,
        };
    }

    partial void OnFacilityChanged(FacilityChoice? value)
    {
        if (_filling || value is null)
        {
            return;
        }

        if (Name.Trim().Length == 0)
        {
            Name = value.Name;
        }

        if (value.Setup is { } setup)
        {
            System = UiText.SystemWithSecurity(setup.SystemName, setup.Security);
            StructureType = setup.TypeName;
        }

        Suggest(overwriteFactor: true);
    }

    partial void OnRigChanged(RigChoice value)
    {
        if (!_filling)
        {
            Suggest(overwriteFactor: true);
        }
    }

    partial void OnFactorBasisChanged(string value)
    {
        OnPropertyChanged(nameof(HasFactorBasis));
    }

    // NPC stations give no bonus and need no profile; player structures need their type and, with a rig, the security.
    private void Suggest(bool overwriteFactor)
    {
        if (Facility is not { } facility)
        {
            FactorBasis = "";
            return;
        }

        if (!AssetLocations.IsStructure(facility.FacilityId))
        {
            FactorBasis = UiText.NpcStationNeedsNoProfile;
            return;
        }

        var setup = facility.Setup;
        var factor = setup?.TypeId is { } typeId ? StructureBonus.MaterialFactor(typeId, Rig.Tier, setup.Security) : null;

        if (factor is not { } suggested)
        {
            FactorBasis = UiText.StructureSetupUnknown;
            return;
        }

        FactorBasis = UiText.FactorSuggestion(StructureBonus.RoleBonus(setup!.TypeId!.Value), Rig.Tier, setup.Security, suggested);

        if (overwriteFactor)
        {
            FactorText = UiText.Factor(suggested);
        }
    }

    private void Fill(StructureProfile? profile)
    {
        _filling = true;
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
        Rig = RigChoices.First(choice => choice.Tier == (profile?.Rig ?? RigTier.None));
        Error = "";
        OnPropertyChanged(nameof(HasError));
        _filling = false;
        Suggest(overwriteFactor: false);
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

/// <summary>A material rig to choose in the profile form.</summary>
public sealed record RigChoice(RigTier Tier, string Label);
