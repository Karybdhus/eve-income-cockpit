namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// A successful ESI response body with the metadata needed for caching and page consistency.
/// </summary>
public sealed record EsiResponse(
    string Body,
    EsiOutcome Outcome,
    DateTimeOffset FetchedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? LastModified,
    int Pages);
