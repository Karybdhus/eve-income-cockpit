using System.Globalization;

using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Income;

/// <summary>
/// Loads the journal of a period, classifies every entry against the user's own characters and
/// summarises income, fees and unassigned money. Used by the overview and the income page.
/// </summary>
public sealed class IncomeReport(
    WalletStore wallet,
    CharacterStore characters,
    AssignmentStore assignments,
    SyncRunStore syncRuns,
    TimeProvider clock)
{
    public TimeProvider Clock => clock;

    /// <summary>Oldest and newest stored journal date, for the month list.</summary>
    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return wallet.JournalRange();
    }

    public IncomeReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var known = characters.List();
        var ownIds = known.Select(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture)).ToHashSet();
        var names = known.ToDictionary(character => character.CharacterId, character => character.Name);

        var decided = assignments.All();
        ManualAssignment? AssignmentOf(JournalEntry entry) => decided.GetValueOrDefault((entry.OwnerCharacterId, entry.Id));

        var entries = wallet.Journal(period.From, period.To)
            .Select(entry => new ClassifiedEntry(entry, JournalClassifier.Classify(entry, ownIds), NameOf(entry, names), AssignmentOf(entry)))
            .ToList();
        var pairs = entries.Select(item => (item.Entry, item.Classification)).ToList();

        return new IncomeReportResult(period, WalletIncome.Summarize(pairs, AssignmentOf), entries)
        {
            FeesAndTaxes = WalletCosts.FeesAndTaxes(pairs),
            UnassignedByType = WalletIncome.UnassignedByType(pairs, AssignmentOf),
            WalletBalance = TotalBalance(known),
            CharacterCount = known.Count(character => character.IsConnected),
            LastCompleteSync = known.Select(character => syncRuns.LastCompleteSync(character.CharacterId)).Max(),
        };
    }

    // Unknown when no character has a stored balance yet; a missing balance is never counted as 0.
    private decimal? TotalBalance(IReadOnlyList<CharacterRecord> known)
    {
        var balances = known.Select(character => wallet.LatestBalance(character.CharacterId)).Where(balance => balance is not null).ToList();

        return balances.Count == 0 ? null : balances.Sum();
    }

    private static string NameOf(JournalEntry entry, Dictionary<string, string> names)
    {
        var id = entry.OwnerCharacterId.ToString(CultureInfo.InvariantCulture);

        return names.TryGetValue(id, out var name) ? name : id;
    }
}
