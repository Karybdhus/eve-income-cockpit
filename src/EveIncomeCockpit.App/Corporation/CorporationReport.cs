using System.Globalization;

using EveIncomeCockpit.Core.Corporation;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Corporation;

namespace EveIncomeCockpit.App.Corporation;

/// <summary>
/// Loads the corporation page: the corporations a connected character may read, and for the chosen one its divisions,
/// the money of the period and the latest entries.
/// </summary>
public sealed class CorporationReport(CorporationStore store, CharacterStore characters, TimeProvider clock)
{
    private const int LatestCount = 10;

    public TimeProvider Clock => clock;

    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        var dates = Corporations().SelectMany(choice => store.Journal(choice.CorporationId)).Select(entry => entry.Date).ToList();

        return dates.Count == 0 ? null : (dates.Min(), dates.Max());
    }

    public CorporationReportResult Load(ReportingPeriod period, long? corporationId)
    {
        ArgumentNullException.ThrowIfNull(period);

        var corporations = Corporations();
        var selected = corporations.FirstOrDefault(choice => choice.CorporationId == corporationId) ?? corporations.FirstOrDefault();

        if (selected is null)
        {
            return new CorporationReportResult(corporations, null, [], CorporationSummary.Of([], period, clock.LocalTimeZone), []);
        }

        var journal = store.Journal(selected.CorporationId);

        return new CorporationReportResult(
            corporations,
            selected,
            store.Divisions(selected.CorporationId),
            CorporationSummary.Of(journal, period, clock.LocalTimeZone, TimeBuckets.SizeFor(period, journal.Select(entry => entry.Date), clock.GetUtcNow())),
            journal.Where(entry => period.Contains(entry.Date)).Take(LatestCount).ToList());
    }

    // Access counts only from connected characters: disconnecting a character withdraws what its roles opened.
    private List<CorporationChoice> Corporations()
    {
        var connected = characters.List().Where(character => character.IsConnected)
            .ToDictionary(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture), character => character.Name);

        return store.Accesses()
            .Where(access => access.OpensFinances && connected.ContainsKey(access.CharacterId))
            .GroupBy(access => access.CorporationId)
            .Select(group => new CorporationChoice(group.Key, group.First().CorporationName, group.Select(access => connected[access.CharacterId]).Order(StringComparer.CurrentCulture).ToList()))
            .OrderBy(choice => choice.Name, StringComparer.CurrentCulture)
            .ToList();
    }
}
