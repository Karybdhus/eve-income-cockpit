using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Corporation;

/// <summary>
/// A corporation's money in a period: what came in and went out, by journal type, without transfers between its own
/// divisions. Without any journal entry the figures are unknown, not 0.
/// </summary>
public sealed record CorporationSummary(decimal? Incoming, decimal? Outgoing, decimal Internal, IReadOnlyList<RefTypeAmount> ByRefType, IReadOnlyList<CorporationDay> Days)
{
    public decimal? Net => Incoming + Outgoing;

    public static CorporationSummary Of(IReadOnlyList<CorporationJournalEntry> entries, ReportingPeriod period, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(zone);

        var inPeriod = entries.Where(entry => period.Contains(entry.Date) && entry.Amount is not null).ToList();

        if (inPeriod.Count == 0)
        {
            return new CorporationSummary(null, null, 0m, [], []);
        }

        var external = inPeriod.Where(entry => !entry.IsInternal).ToList();

        return new CorporationSummary(
            external.Where(entry => entry.Amount > 0m).Sum(entry => entry.Amount!.Value),
            external.Where(entry => entry.Amount < 0m).Sum(entry => entry.Amount!.Value),
            inPeriod.Where(entry => entry.IsInternal && entry.Amount > 0m).Sum(entry => entry.Amount!.Value),
            external.GroupBy(entry => entry.RefType, StringComparer.Ordinal)
                .Select(group => new RefTypeAmount(group.Key, group.Count(), group.Sum(entry => entry.Amount!.Value)))
                .OrderByDescending(row => Math.Abs(row.Amount))
                .ToList(),
            external.GroupBy(entry => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(entry.Date, zone).Date))
                .OrderBy(group => group.Key)
                .Select(group => new CorporationDay(group.Key, group.Sum(entry => entry.Amount!.Value)))
                .ToList());
    }
}

/// <summary>The external money of one journal type in a period.</summary>
public sealed record RefTypeAmount(string RefType, int Count, decimal Amount);

/// <summary>The external net money of one local day.</summary>
public sealed record CorporationDay(DateOnly Date, decimal Net);
