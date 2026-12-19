namespace EveIncomeCockpit.Tests;

/// <summary>A clock that stands still at one moment, in UTC unless a page needs a local time zone.</summary>
internal sealed class FixedClock(DateTimeOffset now, TimeZoneInfo? zone = null) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone { get; } = zone ?? TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow()
    {
        return now;
    }
}
