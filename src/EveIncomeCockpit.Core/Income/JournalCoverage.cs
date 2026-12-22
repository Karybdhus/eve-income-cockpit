namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// Whether the stored journal covers a whole period. Only then does a category without any entry mean 0 ISK;
/// before a character's oldest stored entry its income was never read and stays "not fetched".
/// </summary>
public static class JournalCoverage
{
    /// <summary>
    /// True when the period starts at or after the oldest stored entry of every character with a journal.
    /// The oldest entry is a conservative start: ESI may have returned days before it without any activity.
    /// </summary>
    public static bool Covers(ReportingPeriod period, IEnumerable<DateTimeOffset> oldestEntryPerCharacter)
    {
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(oldestEntryPerCharacter);

        var starts = oldestEntryPerCharacter.ToList();

        return starts.Count > 0 && starts.TrueForAll(start => start <= period.From);
    }
}
