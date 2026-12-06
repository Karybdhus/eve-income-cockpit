using static EveIncomeCockpit.Core.Authorization.EsiScopes;

namespace EveIncomeCockpit.Core.Authorization;

/// <summary>
/// Which scopes each module needs. Nothing outside this table is ever requested.
/// </summary>
public static class ModuleScopes
{
    private static readonly Dictionary<DataModule, string[]> ScopesByModule = new()
    {
        [DataModule.Income] = [EsiScopes.Wallet],
        [DataModule.Contracts] = [EsiScopes.Contracts, EsiScopes.Wallet],
        [DataModule.Mining] = [EsiScopes.Mining],
        [DataModule.Ratting] = [EsiScopes.Wallet, EsiScopes.Assets],
        [DataModule.Sales] = [EsiScopes.Wallet, EsiScopes.Contracts, MarketOrders],
        [DataModule.Industry] = [IndustryJobs, Blueprints, EsiScopes.Assets],
        [DataModule.Assets] = [EsiScopes.Wallet, EsiScopes.Assets, MarketOrders],
        [DataModule.FeeBasis] = [Skills, Standings],
        [DataModule.LocationNames] = [Structures],
        [DataModule.PlanetaryIndustry] = [Planets],
        [DataModule.SkillQueue] = [SkillQueue],
        [DataModule.Implants] = [Implants],
        [DataModule.Clones] = [Clones, Implants],
        [DataModule.StructureMarkets] = [StructureMarkets, Structures],
        // Corporation contracts (esi-contracts.read_corporation_contracts.v1) join with the buyback check, not before.
        [DataModule.Corporation] = [CorporationRoles, CorporationWallets, CorporationDivisions],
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
