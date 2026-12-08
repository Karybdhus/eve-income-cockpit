using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Looks up item types the character owns or trades that are not known yet: English and German name,
/// group, category and meta group. The static data export knows most of them; only the rest is read from the public
/// routes, once per type, and then kept locally.
/// A type ESI no longer knows is skipped and reported, the others are still stored.
/// </summary>
public sealed class ItemTypeSource(
    ItemTypeStore types, string id, DataModule owningModule, Func<string, IEnumerable<int>> neededTypes, StaticUniverse? universe = null)
    : ISyncSource
{
    private readonly StaticUniverse _universe = universe ?? StaticUniverse.None;

    public ItemTypeSource(ItemTypeStore types, AssetStore assets, MarketOrderStore orders, StaticUniverse? universe = null)
        : this(types, "item-types", DataModule.Assets, characterId => OwnedTypes(assets, orders, characterId), universe)
    {
    }

    public string Id => id;

    public DataModule OwningModule => owningModule;

    public IReadOnlyList<string> RequiredScopes { get; } = [];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var known = types.All();
        var missing = neededTypes(context.CharacterId).Distinct().Where(typeId => !known.ContainsKey(typeId)).Order().ToList();
        var skipped = 0;

        foreach (var typeId in missing)
        {
            if ((_universe.Type(typeId) ?? await ReadTypeAsync(context.Esi, typeId, cancellationToken).ConfigureAwait(false)) is { } type)
            {
                types.Save(type);
            }
            else
            {
                skipped++;
            }
        }

        return skipped == 0
            ? SyncSourceResult.Complete
            : SyncSourceResult.PartialCoverage($"{skipped} item types are unknown to ESI.");
    }

    private static HashSet<int> OwnedTypes(AssetStore assets, MarketOrderStore orders, string characterId)
    {
        var needed = assets.CurrentItems(characterId).Select(item => item.TypeId).ToHashSet();
        needed.UnionWith(orders.Current(characterId)?.Orders.Select(order => order.TypeId) ?? []);

        return needed;
    }

    private async Task<ItemType?> ReadTypeAsync(EsiClient esi, int typeId, CancellationToken cancellationToken)
    {
        try
        {
            var english = await esi.GetAsync(TypeRequest(typeId, "en"), cancellationToken).ConfigureAwait(false);
            var german = await esi.GetAsync(TypeRequest(typeId, "de"), cancellationToken).ConfigureAwait(false);
            var (groupId, nameEnglish, metaGroup) = EsiMarketJson.ParseType(english.Body, typeId);
            var (_, nameGerman, _) = EsiMarketJson.ParseType(german.Body, typeId);
            var categoryId = await CategoryOfAsync(esi, groupId, cancellationToken).ConfigureAwait(false);

            return new ItemType(typeId, groupId, categoryId, metaGroup, nameEnglish, nameGerman);
        }
        catch (EsiException error) when (error.StatusCode == 404)
        {
            return null;
        }
    }

    private async Task<int> CategoryOfAsync(EsiClient esi, int groupId, CancellationToken cancellationToken)
    {
        if (types.GroupCategory(groupId) is { } stored)
        {
            return stored;
        }

        var path = "/universe/groups/" + groupId.ToString(CultureInfo.InvariantCulture);
        var response = await esi.GetAsync(new EsiRequest(path, AssetRoutes.Universe), cancellationToken).ConfigureAwait(false);
        var (categoryId, name) = EsiMarketJson.ParseGroup(response.Body, groupId);
        types.SaveGroup(groupId, categoryId, name);

        return categoryId;
    }

    private static EsiRequest TypeRequest(int typeId, string language)
    {
        var path = "/universe/types/" + typeId.ToString(CultureInfo.InvariantCulture);

        return new EsiRequest(path, AssetRoutes.Universe) { Query = new Dictionary<string, string> { ["language"] = language } };
    }
}
