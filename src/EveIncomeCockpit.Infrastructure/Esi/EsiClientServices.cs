namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Collaborators of <see cref="EsiClient"/>: cache, rate guard, pacing, token source and clock.
/// </summary>
public sealed record EsiClientServices(
    EsiCacheStore Cache,
    EsiRateGuard RateGuard,
    EsiPacer Pacer,
    Func<string, CancellationToken, Task<string>> AccessToken,
    TimeProvider Clock);
