using System.Globalization;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Mining;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Mining;

/// <summary>
/// The character's mining ledger of the last 30 days, all pages, merged into the local ledger.
/// </summary>
public sealed class MiningLedgerSource(MiningLedgerStore store, TimeProvider clock) : ISyncSource
{
    public const string SourceId = "mining-ledger";

    public string Id => SourceId;

    public DataModule OwningModule => DataModule.Mining;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Mining];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = new EsiRequest($"/characters/{context.CharacterId}/mining", MiningRoutes.CharacterMining, context.CharacterId);
        var pages = await context.Pages.ReadAllAsync(request, cancellationToken).ConfigureAwait(false);
        var characterId = long.Parse(context.CharacterId, CultureInfo.InvariantCulture);
        var entries = pages.SelectMany(page => Parse(page.Body, characterId)).ToList();

        store.SaveObserved(context.CharacterId, clock.GetUtcNow(), entries);

        return SyncSourceResult.Complete;
    }

    internal static IEnumerable<MiningEntry> Parse(string body, long characterId)
    {
        return EsiAssetJson.ParseList<EntryDto>(body, "mining ledger").Select(dto => dto.Quantity < 0
            ? throw new SyncImportException("ESI mining ledger has a negative quantity.")
            : new MiningEntry(characterId, dto.Date, dto.SolarSystemId, dto.TypeId, dto.Quantity));
    }

    private sealed record EntryDto(DateOnly Date, long Quantity, long SolarSystemId, int TypeId);
}

