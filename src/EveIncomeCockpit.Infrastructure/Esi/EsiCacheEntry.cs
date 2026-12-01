namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// A stored ESI response. Kept across restarts so the app never asks again before <see cref="ExpiresAt"/>.
/// </summary>
public sealed record EsiCacheEntry(
    string Body,
    string? ETag,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? LastModified,
    int Pages,
    DateTimeOffset FetchedAt);
