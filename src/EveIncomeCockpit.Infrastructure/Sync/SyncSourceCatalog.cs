using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// All sync sources the app has. Kept apart from the scope list on purpose: location names, for example,
/// need a scope but are a lookup service, not a sync step. Modules add their sources here.
/// </summary>
public static class SyncSourceCatalog
{
    public static IReadOnlyList<ISyncSource> All { get; } = [];

    /// <summary>Modules the user can enable: only those with at least one implemented source.</summary>
    public static IReadOnlySet<DataModule> AvailableModules(IReadOnlyList<ISyncSource> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);

        return sources.Select(source => source.OwningModule).ToHashSet();
    }
}
