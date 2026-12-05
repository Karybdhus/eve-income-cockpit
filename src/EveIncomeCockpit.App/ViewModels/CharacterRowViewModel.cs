using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Characters;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// One character in the list, as shown to the user, with its module selection and permission state.
/// </summary>
public sealed class CharacterRowViewModel
{
    public CharacterRowViewModel(
        CharacterRecord record,
        IReadOnlySet<DataModule> availableModules,
        DateTimeOffset? lastCompleteSync,
        bool isTrader = false)
    {
        ArgumentNullException.ThrowIfNull(record);

        var consent = ConsentStatus.Evaluate(record.EnabledModules, record.GrantedScopes);

        CharacterId = record.CharacterId;
        Name = record.Name;
        Status = record.IsConnected ? UiText.Connected : UiText.Disconnected;
        LastSync = UiText.LastCompleteSync(lastCompleteSync);
        IsConnected = record.IsConnected;
        CanGrant = record.IsConnected && !consent.IsCurrent;
        Permissions = PermissionText(consent);
        Modules = record.IsConnected ? ModuleToggles(record, availableModules) : [];
        IsTrader = isTrader;
    }

    public string CharacterId { get; }

    public string Name { get; }

    public string Status { get; }

    public string LastSync { get; }

    public bool IsConnected { get; }

    /// <summary>The selection differs from what CCP granted: a grant login would change something.</summary>
    public bool CanGrant { get; }

    public string Permissions { get; }

    public IReadOnlyList<ModuleToggleViewModel> Modules { get; }

    /// <summary>The user marked this character as a trader: its purchases join the shared trading stock.</summary>
    public bool IsTrader { get; }

    private static string PermissionText(ConsentStatus consent)
    {
        if (consent.NeedsGrant)
        {
            return UiText.PermissionsMissing(consent.MissingModules);
        }

        return consent.IsCurrent ? UiText.PermissionsCurrent : UiText.PermissionsReducible;
    }

    private static List<ModuleToggleViewModel> ModuleToggles(CharacterRecord record, IReadOnlySet<DataModule> available)
    {
        return Enum.GetValues<DataModule>()
            .Select(module => new ModuleToggleViewModel(
                record.CharacterId,
                module,
                record.EnabledModules.Contains(module),
                available.Contains(module)))
            .ToList();
    }
}
