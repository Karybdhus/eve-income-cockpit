namespace EveIncomeCockpit.Core.Authorization;

/// <summary>
/// Compares a character's selected modules with the scopes CCP granted.
/// </summary>
public sealed record ConsentStatus(IReadOnlyList<DataModule> MissingModules, IReadOnlyList<string> UnusedScopes)
{
    /// <summary>Selected modules whose scopes are all granted; only these are synced.</summary>
    public bool IsCurrent => MissingModules.Count == 0 && UnusedScopes.Count == 0;

    public bool NeedsGrant => MissingModules.Count > 0;

    public static ConsentStatus Evaluate(IEnumerable<DataModule> selected, IEnumerable<string> granted)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(granted);

        var selectedModules = selected.ToList();
        var grantedScopes = granted.ToHashSet(StringComparer.Ordinal);
        var missing = selectedModules.Where(module => !ModuleScopes.For(module).All(grantedScopes.Contains)).ToList();
        var required = ModuleScopes.RequiredFor(selectedModules).ToHashSet(StringComparer.Ordinal);
        var unused = grantedScopes.Where(scope => !required.Contains(scope)).Order(StringComparer.Ordinal).ToList();

        return new ConsentStatus(missing, unused);
    }
}
