using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// Which data a sync reads: everything, or only the modules one page shows (such as the wallet for the overview).
/// A narrow sync reads those modules for every connected character, including their names and prices.
/// </summary>
public sealed class SyncScope
{
    private readonly HashSet<DataModule>? _modules;

    private SyncScope(HashSet<DataModule>? modules)
    {
        _modules = modules;
    }

    public static SyncScope Everything { get; } = new(null);

    public bool IsEverything => _modules is null;

    public static SyncScope Of(params DataModule[] modules)
    {
        ArgumentNullException.ThrowIfNull(modules);

        if (modules.Length == 0)
        {
            throw new ArgumentException("A narrow sync needs at least one module.", nameof(modules));
        }

        return new SyncScope([.. modules]);
    }

    public bool Includes(DataModule module)
    {
        return _modules is null || _modules.Contains(module);
    }
}
