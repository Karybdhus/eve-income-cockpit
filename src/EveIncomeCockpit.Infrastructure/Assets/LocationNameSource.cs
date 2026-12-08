using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Names the NPC stations and solar systems the character's assets are in (public routes, once per place).
/// Player structures need their own scope: <see cref="StructureNameSource"/> names them.
/// </summary>
public sealed class LocationNameSource(LocationNameStore names, AssetStore assets, StaticUniverse? universe = null) : ISyncSource
{
    private readonly StaticUniverse _universe = universe ?? StaticUniverse.None;

    public string Id => "location-names";

    public DataModule OwningModule => DataModule.Assets;

    public IReadOnlyList<string> RequiredScopes { get; } = [];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var known = names.All();
        var missing = AssetLocations.Resolve(assets.CurrentItems(context.CharacterId)).Values
            .Where(place => place.Kind != PlaceKind.Structure && !known.ContainsKey(place.LocationId))
            .Distinct()
            .ToList();

        foreach (var place in missing)
        {
            names.Save(place.LocationId, await NameOfAsync(context, place, cancellationToken).ConfigureAwait(false));
        }

        return SyncSourceResult.Complete;
    }

    // Systems come from the static data export, NPC stations still from ESI.
    private async Task<string> NameOfAsync(SyncSourceContext context, AssetPlace place, CancellationToken cancellationToken)
    {
        if (place.Kind != PlaceKind.Station && _universe.System(place.LocationId) is { } system)
        {
            return system.Name;
        }

        var response = await context.Esi.GetAsync(Request(place), cancellationToken).ConfigureAwait(false);

        return EsiMarketJson.ParseName(response.Body);
    }

    private static EsiRequest Request(AssetPlace place)
    {
        var kind = place.Kind == PlaceKind.Station ? "stations" : "systems";

        return new EsiRequest($"/universe/{kind}/{place.LocationId.ToString(CultureInfo.InvariantCulture)}", AssetRoutes.Universe);
    }
}
