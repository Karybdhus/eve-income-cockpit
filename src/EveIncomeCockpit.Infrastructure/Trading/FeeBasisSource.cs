using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Trading;

/// <summary>
/// Reads the character's trading skills and NPC standings and stores them as one reading; both or nothing.
/// </summary>
public sealed class FeeBasisSource(FeeBasisStore store) : ISyncSource
{
    public string Id => "fee-basis";

    public DataModule OwningModule => DataModule.FeeBasis;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Skills, EsiScopes.Standings];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var skills = await context.Esi.GetAsync(
            new EsiRequest($"/characters/{context.CharacterId}/skills", FeeBasisRoutes.CharacterSkills, context.CharacterId), cancellationToken).ConfigureAwait(false);
        var standings = await context.Esi.GetAsync(
            new EsiRequest($"/characters/{context.CharacterId}/standings", FeeBasisRoutes.CharacterStandings, context.CharacterId), cancellationToken).ConfigureAwait(false);

        var levels = EsiFeeBasisJson.ParseSkillLevels(skills.Body);
        store.Save(
            context.CharacterId,
            levels.GetValueOrDefault(FeeBasis.BrokerRelationsSkill),
            levels.GetValueOrDefault(FeeBasis.AdvancedBrokerRelationsSkill),
            levels.GetValueOrDefault(FeeBasis.AccountingSkill),
            EsiFeeBasisJson.ParseNpcStandings(standings.Body));

        return SyncSourceResult.Complete;
    }
}
