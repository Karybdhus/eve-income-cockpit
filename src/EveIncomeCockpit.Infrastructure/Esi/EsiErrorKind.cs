namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Error categories the sync reports separately.
/// </summary>
public enum EsiErrorKind
{
    AuthorizationMissing,
    RateLimited,
    Unavailable,
    Timeout,
    NetworkError,
    RequestFailed,
    InconsistentPages,
}
