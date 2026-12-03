using System.Globalization;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Trading;

/// <summary>
/// Finds the owning NPC corporation and its faction for the NPC stations the character placed orders at, and
/// for the five trade hubs the fee calculator offers (public routes, once per station).
/// </summary>
public sealed class StationOwnerSource(FeeBasisStore store, MarketOrderArchive orders) : ISyncSource
{
    public static IReadOnlyList<long> TradeHubs { get; } = [60003760, 60008494, 60011866, 60005686, 60004588];

    private const long FirstNpcStation = 60_000_000;
    private const long FirstPlayerStructure = 64_000_000;

    public string Id => "station-owners";

    public DataModule OwningModule => DataModule.FeeBasis;

    public IReadOnlyList<string> RequiredScopes { get; } = [];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var characterId = long.Parse(context.CharacterId, CultureInfo.InvariantCulture);
        var known = store.StationOwners();
        var missing = orders.All()
            .Where(order => order.CharacterId == characterId)
            .Select(order => order.LocationId)
            .Concat(TradeHubs)
            .Where(station => station is >= FirstNpcStation and < FirstPlayerStructure && !known.ContainsKey(station))
            .Distinct()
            .ToList();

        foreach (var station in missing)
        {
            store.SaveStationOwner(await ReadOwnerAsync(context.Esi, station, cancellationToken).ConfigureAwait(false));
        }

        return SyncSourceResult.Complete;
    }

    private static async Task<StationOwner> ReadOwnerAsync(EsiClient esi, long station, CancellationToken cancellationToken)
    {
        var stationPath = $"/universe/stations/{station.ToString(CultureInfo.InvariantCulture)}";
        var stationResponse = await esi.GetAsync(new EsiRequest(stationPath, FeeBasisRoutes.Universe), cancellationToken).ConfigureAwait(false);
        var corporation = EsiFeeBasisJson.ParseStationOwner(stationResponse.Body);

        var corporationPath = $"/corporations/{corporation.ToString(CultureInfo.InvariantCulture)}";
        var corporationResponse = await esi.GetAsync(new EsiRequest(corporationPath, FeeBasisRoutes.Corporation), cancellationToken).ConfigureAwait(false);

        return new StationOwner(station, corporation, EsiFeeBasisJson.ParseCorporationFaction(corporationResponse.Body));
    }
}
