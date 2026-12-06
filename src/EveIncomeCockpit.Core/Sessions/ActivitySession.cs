namespace EveIncomeCockpit.Core.Sessions;

/// <summary>
/// A stretch of play the user marks for a group of characters: running until ended, or entered afterwards with both
/// times. Its window is half open, [Start, End): a payment exactly at the end belongs to the next session.
/// </summary>
public sealed record ActivitySession(long Id, string Name, DateTimeOffset Start, DateTimeOffset? End, IReadOnlyList<long> Members)
{
    public bool IsRunning => End is null;

    public DateTimeOffset EndOr(DateTimeOffset now)
    {
        return End ?? now;
    }

    public bool Contains(DateTimeOffset time, DateTimeOffset now)
    {
        return time >= Start && time < EndOr(now);
    }

    /// <summary>Two sessions clash when they share a character and their windows overlap; both would claim the same bounty.</summary>
    public bool ClashesWith(ActivitySession other, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Members.Intersect(other.Members).Any() && Start < other.EndOr(now) && other.Start < EndOr(now);
    }
}
