namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Whether all pages of a paginated route must come from the same data version.
/// </summary>
public enum PageVersioning
{
    /// <summary>A snapshot: every page must share one Last-Modified.</summary>
    SingleSnapshot,

    /// <summary>An append-only history: pages may differ; the caller merges by id.</summary>
    IndependentPages,
}
