using System.Text.RegularExpressions;

namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Spaces out contract calls per character. Personal and corporation contracts share an older
/// character-level throttle at CCP; cached reads are never delayed because they send no request.
/// </summary>
public sealed partial class EsiPacer(TimeSpan spacing, TimeProvider clock, Func<TimeSpan, CancellationToken, Task> delay)
{
    private readonly Dictionary<string, DateTimeOffset> _nextSlot = [];
    private readonly Lock _gate = new();

    public EsiPacer(TimeSpan spacing, TimeProvider clock)
        : this(spacing, clock, (wait, token) => Task.Delay(wait, clock, token))
    {
    }

    public static bool Applies(string path)
    {
        return ContractPath().IsMatch(path);
    }

    public Task PaceAsync(string characterKey, CancellationToken cancellationToken)
    {
        var wait = ReserveSlot(characterKey);

        return wait > TimeSpan.Zero ? delay(wait, cancellationToken) : Task.CompletedTask;
    }

    // Reserving the slot up front keeps parallel callers in a queue instead of a burst.
    private TimeSpan ReserveSlot(string characterKey)
    {
        lock (_gate)
        {
            var now = clock.GetUtcNow();
            var slot = _nextSlot.TryGetValue(characterKey, out var next) && next > now ? next : now;
            _nextSlot[characterKey] = slot + spacing;

            return slot - now;
        }
    }

    [GeneratedRegex(@"^/(?:characters|corporations)/\d+/contracts(?:/|$)", RegexOptions.CultureInvariant)]
    private static partial Regex ContractPath();
}
