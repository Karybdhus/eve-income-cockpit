namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Loads CCP's signing keys once and reuses them for a day, so every login or refresh does not
/// fetch the JWKS again.
/// </summary>
public sealed class SigningKeyCache(HttpClient httpClient, TimeProvider timeProvider) : IDisposable
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    private readonly SemaphoreSlim _lock = new(1, 1);
    private SigningKeys? _keys;
    private DateTimeOffset _loadedAt;

    public async Task<SigningKeys> GetAsync(CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (_keys is null || timeProvider.GetUtcNow() - _loadedAt > Lifetime)
            {
                _keys = await SigningKeys.LoadAsync(httpClient, cancellationToken).ConfigureAwait(false);
                _loadedAt = timeProvider.GetUtcNow();
            }

            return _keys;
        }
        finally
        {
            _lock.Release();
        }
    }

    public void Dispose()
    {
        _lock.Dispose();
    }
}
