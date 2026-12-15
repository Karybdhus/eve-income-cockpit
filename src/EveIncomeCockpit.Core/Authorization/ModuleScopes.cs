using static EveIncomeCockpit.Core.Authorization.EsiScopes;

namespace EveIncomeCockpit.Core.Authorization;

/// <summary>
/// Which scopes each module needs: exactly the scopes its sync sources call ESI with. Nothing outside this table is ever requested.
/// </summary>
public static class ModuleScopes
{
    private static readonly Dictionary<DataModule, string[]> ScopesByModule = new()
    {
        [DataModule.Income] = [EsiScopes.Wallet],
        [DataModule.Contracts] = [EsiScopes.Contracts],
        [DataModule.Mining] = [EsiScopes.Mining],
        [DataModule.Industry] = [IndustryJobs, Blueprints],
        [DataModule.Assets] = [EsiScopes.Wallet, EsiScopes.Assets, MarketOrders, Structures],
        [DataModule.FeeBasis] = [Skills, Standings],
        [DataModule.PlanetaryIndustry] = [Planets],
        [DataModule.Corporation] = [CorporationRoles, CorporationWallets, CorporationDivisions, CorporationContracts],
        [DataModule.Incursions] = [EsiScopes.Loyalty],
    };

    public static IReadOnlyList<string> For(DataModule module)
    {
        return ScopesByModule.TryGetValue(module, out var scopes)
            ? scopes
            : throw new ArgumentOutOfRangeException(nameof(module), module, "Unknown data module.");
    }

    /// <summary>The union of all scopes the given modules need, sorted and without duplicates.</summary>
    public static IReadOnlyList<string> RequiredFor(IEnumerable<DataModule> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);

        return modules.SelectMany(For).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }

    public static IReadOnlySet<string> AllKnown()
    {
        return ScopesByModule.Values.SelectMany(scopes => scopes).ToHashSet(StringComparer.Ordinal);
    }
}
