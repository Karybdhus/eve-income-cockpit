using System.Globalization;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Mining;
/// <summary>
/// Names the solar systems the character mined in (public route, once per system).
/// </summary>
public sealed class MiningSystemNameSource(LocationNameStore names, MiningLedgerStore ledger, StaticUniverse? universe = null) : ISyncSource
{
    private readonly StaticUniverse _universe = universe ?? StaticUniverse.None;

    public string Id => "mining-system-names";

    public DataModule OwningModule => DataModule.Mining;

    public IReadOnlyList<string> RequiredScopes { get; } = [];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var known = names.All();

        foreach (var system in ledger.SystemsOf(context.CharacterId).Where(system => !known.ContainsKey(system)))
        {
            if (_universe.System(system) is { } listed)
            {
                names.Save(system, listed.Name);
                continue;
            }

            var request = new EsiRequest($"/universe/systems/{system.ToString(CultureInfo.InvariantCulture)}", AssetRoutes.Universe);
            var response = await context.Esi.GetAsync(request, cancellationToken).ConfigureAwait(false);
            names.Save(system, EsiMarketJson.ParseName(response.Body));
        }

        return SyncSourceResult.Complete;
    }
}

