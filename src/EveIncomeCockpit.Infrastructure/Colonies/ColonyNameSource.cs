using System.Globalization;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Colonies;

/// <summary>
/// Names the planets and systems of the character's colonies (public routes, once per id). Planet and system ids
/// never overlap, so both share the location names.
/// </summary>
public sealed class ColonyNameSource(LocationNameStore names, ColonyStore colonies, StaticUniverse? universe = null) : ISyncSource
{
    private readonly StaticUniverse _universe = universe ?? StaticUniverse.None;

    private const long FirstPlanetId = 40000000;

    public string Id => "colony-names";

    public DataModule OwningModule => DataModule.PlanetaryIndustry;

    public IReadOnlyList<string> RequiredScopes { get; } = [];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var known = names.All();

        foreach (var id in colonies.LocationsOf(context.CharacterId).Distinct().Where(id => !known.ContainsKey(id)))
        {
            if (_universe.System(id) is { } system)
            {
                names.Save(id, system.Name);
                continue;
            }

            var route = id >= FirstPlanetId ? "planets" : "systems";
            var request = new EsiRequest($"/universe/{route}/{id.ToString(CultureInfo.InvariantCulture)}", AssetRoutes.Universe);
            var response = await context.Esi.GetAsync(request, cancellationToken).ConfigureAwait(false);
            names.Save(id, EsiMarketJson.ParseName(response.Body));
        }

        return SyncSourceResult.Complete;
    }
}
