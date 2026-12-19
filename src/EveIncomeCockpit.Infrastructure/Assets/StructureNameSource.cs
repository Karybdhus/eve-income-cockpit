using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Names the player structures the character has assets, industry jobs or market orders in, or sent a contract from
/// (<paramref name="contractStarts"/>, such as corporation buyback contracts), with their type and system, and reads the security of those systems from the public route. Only characters with docking access may
/// read a structure, so a refused or unknown structure is noted for this character and asked again a week later at
/// the earliest; a few lookups per run keep the requests spread out.
/// </summary>
public sealed class StructureNameSource(
    LocationNameStore names, AssetStore assets, MarketOrderStore orders, IndustryJobStore jobs, TimeProvider clock, StaticUniverse? universe = null,
    Func<string, IEnumerable<long>>? contractStarts = null) : ISyncSource
{
    private readonly StaticUniverse _universe = universe ?? StaticUniverse.None;

    private const int LookupsPerRun = 20;
    private static readonly TimeSpan RetryAfter = TimeSpan.FromDays(7);

    public string Id => "structure-names";

    public DataModule OwningModule => DataModule.Assets;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Structures];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var known = names.StructureFacts();
        var missed = names.MissedSince(context.CharacterId, clock.GetUtcNow() - RetryAfter);
        var wanted = StructuresOf(context.CharacterId).Where(id => !known.ContainsKey(id) && !missed.Contains(id)).Take(LookupsPerRun).ToList();

        foreach (var structureId in wanted)
        {
            await LookUpAsync(context, structureId, cancellationToken).ConfigureAwait(false);
        }

        await ReadSecuritiesAsync(context, cancellationToken).ConfigureAwait(false);

        return SyncSourceResult.Complete;
    }

    private async Task ReadSecuritiesAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        var known = names.Securities();
        var unknown = names.StructureFacts().Values.Select(facts => facts.SolarSystemId).Distinct().Where(id => !known.ContainsKey(id)).ToList();

        foreach (var system in unknown.Select(_universe.System).OfType<StaticSolarSystem>())
        {
            names.SaveSystem(system.SystemId, system.Name, system.Security);
        }

        foreach (var systemId in unknown.Where(id => _universe.System(id) is null).Take(LookupsPerRun))
        {
            var request = new EsiRequest($"/universe/systems/{systemId.ToString(CultureInfo.InvariantCulture)}", AssetRoutes.Universe);
            var response = await context.Esi.GetAsync(request, cancellationToken).ConfigureAwait(false);
            var (name, security) = EsiMarketJson.ParseSystem(response.Body);
            names.SaveSystem(systemId, name, security);
        }
    }

    private async Task LookUpAsync(SyncSourceContext context, long structureId, CancellationToken cancellationToken)
    {
        var request = new EsiRequest($"/universe/structures/{structureId.ToString(CultureInfo.InvariantCulture)}", AssetRoutes.Universe, context.CharacterId);

        try
        {
            var response = await context.Esi.GetAsync(request, cancellationToken).ConfigureAwait(false);
            var (name, typeId, systemId) = EsiMarketJson.ParseStructure(response.Body);
            names.SaveStructure(structureId, name, typeId, systemId);
        }
        catch (EsiException error) when (error.StatusCode is 403 or 404)
        {
            names.SaveMiss(structureId, context.CharacterId, clock.GetUtcNow());
        }
    }

    private IEnumerable<long> StructuresOf(string characterId)
    {
        var inAssets = AssetLocations.Resolve(assets.CurrentItems(characterId)).Values.Select(place => place.LocationId);
        var inJobs = jobs.All().Where(stored => stored.CharacterId == characterId).Select(stored => stored.Job.Place.StationId);
        var inOrders = orders.Current(characterId)?.Orders.Select(order => order.LocationId) ?? [];

        var inContracts = contractStarts?.Invoke(characterId) ?? [];

        return inAssets.Concat(inJobs).Concat(inOrders).Concat(inContracts).Where(AssetLocations.IsStructure).Distinct();
    }
}
