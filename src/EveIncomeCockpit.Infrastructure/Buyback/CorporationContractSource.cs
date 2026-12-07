using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Corporation;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Buyback;

/// <summary>
/// Reads the item exchanges members sent to the corporation, for the buyback check. Only a character whose role check
/// of this run opened the finances reads them; ESI checks the role again on every request. Items of open contracts,
/// issuer names and NPC station names follow, a few per run.
/// </summary>
public sealed class CorporationContractSource(
    CorporationContractStore contracts, CorporationStore corporation, PublicNameStore names, LocationNameStore locations, TimeProvider clock) : ISyncSource
{
    private const int ItemReadsPerRun = 30;
    private const int NameLookupsPerRun = 20;
    private static readonly TimeSpan RoleCheckAge = TimeSpan.FromMinutes(30);

    public string Id => "corporation-contracts";

    public DataModule OwningModule => DataModule.Corporation;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.CorporationRoles, EsiScopes.CorporationContracts];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var characterId = long.Parse(context.CharacterId, CultureInfo.InvariantCulture);
        var access = corporation.Accesses()
            .FirstOrDefault(access => access.CharacterId == characterId && access.OpensFinances && access.CheckedAt >= clock.GetUtcNow() - RoleCheckAge);

        if (access is null)
        {
            return SyncSourceResult.Complete;
        }

        await ReadContractsAsync(context, access.CorporationId, cancellationToken).ConfigureAwait(false);
        var result = await ReadItemsAsync(context, access.CorporationId, cancellationToken).ConfigureAwait(false);
        await ReadNamesAsync(context, cancellationToken).ConfigureAwait(false);

        return result;
    }

    private async Task ReadContractsAsync(SyncSourceContext context, long corporationId, CancellationToken cancellationToken)
    {
        var request = new EsiRequest($"/corporations/{Text(corporationId)}/contracts", CorporationRoutes.Contracts, context.CharacterId);
        var pages = await context.Pages.ReadAllAsync(request, cancellationToken, PageVersioning.IndependentPages).ConfigureAwait(false);
        var toCorporation = pages.SelectMany(page => EsiContractJson.ParseContracts(page.Body))
            .Where(contract => contract.Type == ContractType.ItemExchange && contract.AssigneeId == corporationId && !contract.ForCorporation && contract.IssuerId != corporationId)
            .DistinctBy(contract => contract.ContractId)
            .ToList();

        contracts.Save(corporationId, toCorporation, clock.GetUtcNow());
    }

    private async Task<SyncSourceResult> ReadItemsAsync(SyncSourceContext context, long corporationId, CancellationToken cancellationToken)
    {
        var pending = contracts.ItemsToRead(corporationId, ItemReadsPerRun + 1);

        foreach (var contractId in pending.Take(ItemReadsPerRun))
        {
            var path = $"/corporations/{Text(corporationId)}/contracts/{Text(contractId)}/items";

            try
            {
                var response = await context.Esi.GetAsync(new EsiRequest(path, CorporationRoutes.Contracts, context.CharacterId), cancellationToken).ConfigureAwait(false);
                contracts.SaveItems(contractId, EsiContractJson.ParseItems(response.Body));
            }
            catch (EsiException error) when (error.StatusCode == 404)
            {
                contracts.MarkItemsUnavailable(contractId);
            }
            catch (EsiException error) when (error.Kind is EsiErrorKind.RateLimited or EsiErrorKind.Unavailable)
            {
                return SyncSourceResult.PartialCoverage("Corporation contract items paused by ESI limits; the next sync continues.");
            }
        }

        return pending.Count > ItemReadsPerRun
            ? SyncSourceResult.PartialCoverage("More corporation contract items remain; the next sync continues.")
            : SyncSourceResult.Complete;
    }

    // Issuer names come from the public character route, NPC station names from the public station route.
    private async Task ReadNamesAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        var known = names.All();
        var places = locations.All();
        var stored = contracts.All();
        var issuers = stored.Select(entry => entry.Contract.IssuerId).Distinct().Where(id => !known.ContainsKey(id)).Take(NameLookupsPerRun).ToList();
        var stations = stored.Select(entry => entry.Contract.StartLocationId).OfType<long>().Distinct()
            .Where(id => !AssetLocations.IsStructure(id) && !places.ContainsKey(id)).Take(NameLookupsPerRun).ToList();

        foreach (var issuer in issuers)
        {
            var response = await context.Esi.GetAsync(new EsiRequest($"/characters/{Text(issuer)}", CorporationRoutes.Character), cancellationToken).ConfigureAwait(false);
            names.Save(issuer, EsiMarketJson.ParseName(response.Body));
        }

        foreach (var station in stations)
        {
            var response = await context.Esi.GetAsync(new EsiRequest($"/universe/stations/{Text(station)}", AssetRoutes.Universe), cancellationToken).ConfigureAwait(false);
            locations.Save(station, EsiMarketJson.ParseName(response.Body));
        }
    }

    private static string Text(long id)
    {
        return id.ToString(CultureInfo.InvariantCulture);
    }
}
