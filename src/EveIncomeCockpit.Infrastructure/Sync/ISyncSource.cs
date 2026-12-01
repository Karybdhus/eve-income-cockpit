using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// One importable ESI data source of a module (for example the wallet journal).
/// The scope list belongs to the module; a source only states which of those scopes it reads.
/// </summary>
public interface ISyncSource
{
    /// <summary>Stable id stored with every step; never rename after release.</summary>
    string Id { get; }

    DataModule OwningModule { get; }

    IReadOnlyList<string> RequiredScopes { get; }

    /// <summary>
    /// Fetches, validates and stores the data. A failure must leave previously stored data untouched.
    /// </summary>
    Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken);
}
