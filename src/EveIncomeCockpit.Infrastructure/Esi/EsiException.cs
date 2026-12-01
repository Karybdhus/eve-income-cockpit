namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// A failed ESI request. Messages never contain tokens or response bodies.
/// </summary>
public sealed class EsiException : Exception
{
    public EsiException()
    {
    }

    public EsiException(string message)
        : base(message)
    {
    }

    public EsiException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public EsiException(EsiErrorKind kind, string message, DateTimeOffset? retryAt = null, int? statusCode = null)
        : base(message)
    {
        Kind = kind;
        RetryAt = retryAt;
        StatusCode = statusCode;
    }

    public EsiErrorKind Kind { get; } = EsiErrorKind.RequestFailed;

    /// <summary>Earliest time a new attempt makes sense, if known.</summary>
    public DateTimeOffset? RetryAt { get; }

    /// <summary>HTTP status, or null when the app blocked the request itself.</summary>
    public int? StatusCode { get; }

    public bool IsLocalBlock => Kind == EsiErrorKind.RateLimited && StatusCode is null;
}
