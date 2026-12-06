using System.Globalization;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Colonies;

/// <summary>
/// The character's colonies with their layouts. Every layout is read before anything is stored, so a failed read
/// keeps the previous colonies whole.
/// </summary>
public sealed class ColonySource(ColonyStore store, TimeProvider clock) : ISyncSource
{
    public string Id => "colonies";

    public DataModule OwningModule => DataModule.PlanetaryIndustry;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Planets];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var characterId = long.Parse(context.CharacterId, CultureInfo.InvariantCulture);
        var path = $"/characters/{context.CharacterId}/planets";
        var list = await context.Esi.GetAsync(new EsiRequest(path, ColonyRoutes.CharacterPlanets, context.CharacterId), cancellationToken).ConfigureAwait(false);
        var colonies = new List<Colony>();

        foreach (var header in EsiColonyJson.ParseList(list.Body, characterId))
        {
            var request = new EsiRequest($"{path}/{header.PlanetId.ToString(CultureInfo.InvariantCulture)}", ColonyRoutes.CharacterPlanets, context.CharacterId);
            var layout = await context.Esi.GetAsync(request, cancellationToken).ConfigureAwait(false);
            colonies.Add(new Colony(characterId, header.PlanetId, header.SolarSystemId, header.PlanetType, header.UpgradeLevel, header.LastUpdate, EsiColonyJson.ParsePins(layout.Body)));
        }

        store.Replace(context.CharacterId, clock.GetUtcNow(), colonies);

        return SyncSourceResult.Complete;
    }
}
