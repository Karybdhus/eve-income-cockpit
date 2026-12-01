namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// How a response was obtained. Only <see cref="Updated"/> is a new data version.
/// </summary>
public enum EsiOutcome
{
    /// <summary>Fresh data from ESI.</summary>
    Updated,

    /// <summary>ESI confirmed the cached data with 304; counts as checked, not as new data.</summary>
    Unchanged,

    /// <summary>The cache was still valid, no request was sent.</summary>
    CacheValid,
}
