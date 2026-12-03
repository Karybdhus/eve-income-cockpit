namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// One point of the wealth history. Null values are unknown; <see cref="GapBefore"/> means there was no
/// measurement for a long time before this point.
/// </summary>
public sealed record WealthPoint(DateTimeOffset Time, decimal? Secured, decimal? Pending, bool GapBefore);
