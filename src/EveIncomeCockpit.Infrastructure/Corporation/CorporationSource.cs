using System.Globalization;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Corporation;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.Infrastructure.Corporation;

/// <summary>
/// Checks the character's corporation roles on every run and, only with a finance role, reads the corporation's
/// division names (Director only), wallet balances and the journal of all seven divisions. A refused request
/// withdraws the stored access before the error is reported.
/// </summary>
public sealed class CorporationSource(CorporationStore store, TimeProvider clock) : ISyncSource
{
    private const int DivisionCount = 7;

    public string Id => "corporation";

    public DataModule OwningModule => DataModule.Corporation;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.CorporationRoles, EsiScopes.CorporationWallets, EsiScopes.CorporationDivisions];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            var access = await CheckAccessAsync(context, cancellationToken).ConfigureAwait(false);
            store.SaveAccess(access);

            if (access.OpensFinances)
            {
                await ReadFinancesAsync(context, access, cancellationToken).ConfigureAwait(false);
            }

            return SyncSourceResult.Complete;
        }
        catch (EsiException error) when (error.Kind == EsiErrorKind.AuthorizationMissing)
        {
            store.WithdrawAccess(context.CharacterId);
            throw;
        }
    }

    private async Task<CorporationAccess> CheckAccessAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        var character = await context.Esi.GetAsync(new EsiRequest($"/characters/{context.CharacterId}", CorporationRoutes.Character), cancellationToken).ConfigureAwait(false);
        var corporationId = EsiCorporationJson.ParseCorporationId(character.Body);
        var corporation = await context.Esi.GetAsync(new EsiRequest($"/corporations/{Text(corporationId)}", CorporationRoutes.Corporation), cancellationToken).ConfigureAwait(false);
        var name = EsiCorporationJson.ParseName(corporation.Body);
        var characterId = long.Parse(context.CharacterId, CultureInfo.InvariantCulture);

        if (!CorporationRoles.IsPlayerCorporation(corporationId))
        {
            return new CorporationAccess(characterId, corporationId, name, [], OpensFinances: false, clock.GetUtcNow());
        }

        var roles = await context.Esi.GetAsync(new EsiRequest($"/characters/{context.CharacterId}/roles", CorporationRoutes.Character, context.CharacterId), cancellationToken).ConfigureAwait(false);
        var granted = EsiCorporationJson.ParseRoles(roles.Body);

        return new CorporationAccess(characterId, corporationId, name, granted, CorporationRoles.OpensFinances(granted), clock.GetUtcNow());
    }

    private async Task ReadFinancesAsync(SyncSourceContext context, CorporationAccess access, CancellationToken cancellationToken)
    {
        var path = $"/corporations/{Text(access.CorporationId)}";

        if (access.IsDirector)
        {
            var divisions = await context.Esi.GetAsync(new EsiRequest($"{path}/divisions", CorporationRoutes.Divisions, context.CharacterId), cancellationToken).ConfigureAwait(false);
            store.SaveDivisionNames(access.CorporationId, EsiCorporationJson.ParseWalletDivisionNames(divisions.Body));
        }

        var balances = await context.Esi.GetAsync(new EsiRequest($"{path}/wallets", CorporationRoutes.Wallet, context.CharacterId), cancellationToken).ConfigureAwait(false);
        store.SaveBalances(access.CorporationId, EsiCorporationJson.ParseBalances(balances.Body));

        for (var division = 1; division <= DivisionCount; division++)
        {
            var request = new EsiRequest($"{path}/wallets/{division.ToString(CultureInfo.InvariantCulture)}/journal", CorporationRoutes.Wallet, context.CharacterId);
            var pages = await context.Pages.ReadAllAsync(request, cancellationToken, PageVersioning.IndependentPages).ConfigureAwait(false);
            var entries = pages.SelectMany(page => EsiWalletJson.ParseJournal(page.Body, access.CorporationId))
                .Select(entry => new CorporationJournalEntry(entry.Id, access.CorporationId, division, entry.Date, entry.RefType, entry.Amount,
                    entry.FirstPartyId, entry.SecondPartyId, entry.Description))
                .ToList();
            store.SaveJournal(entries);
        }
    }

    private static string Text(long id)
    {
        return id.ToString(CultureInfo.InvariantCulture);
    }
}
