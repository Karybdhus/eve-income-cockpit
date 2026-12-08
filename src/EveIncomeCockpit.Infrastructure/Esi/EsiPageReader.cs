namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Reads every page of a paginated route. The page count must stay the same. By default all pages must
/// also share one Last-Modified (a snapshot such as assets) among the freshly delivered pages; a mixed set is
/// rejected instead of imported.
/// Append-only histories (wallet journal, corporation contracts) may have pages with their own cache times;
/// the caller then merges by record id and rejects contradicting duplicates.
/// </summary>
public sealed class EsiPageReader(EsiClient client)
{
    public async Task<IReadOnlyList<EsiResponse>> ReadAllAsync(
        EsiRequest request,
        CancellationToken cancellationToken,
        PageVersioning versioning = PageVersioning.SingleSnapshot)
    {
        ArgumentNullException.ThrowIfNull(request);

        var first = await client.GetAsync(request.WithPage(1), cancellationToken).ConfigureAwait(false);
        var pages = new List<EsiResponse> { first };

        // The whole batch is read before validation, so a retry waits for every conflicting cache page at once.
        for (var page = 2; page <= first.Pages; page++)
        {
            pages.Add(await client.GetAsync(request.WithPage(page), cancellationToken).ConfigureAwait(false));
        }

        EnsureConsistent(pages, versioning);

        return pages;
    }

    private static void EnsureConsistent(List<EsiResponse> pages, PageVersioning versioning)
    {
        var first = pages[0];
        var pageCountChanged = pages.Exists(page => page.Pages != first.Pages);
        var versionChanged = versioning == PageVersioning.SingleSnapshot && FreshVersions(pages).Count > 1;

        if (pageCountChanged || versionChanged)
        {
            var retryAt = pages.Max(page => page.ExpiresAt);
            throw new EsiException(EsiErrorKind.InconsistentPages, "ESI pages belong to different data versions; retry later.", retryAt);
        }
    }

    // Only freshly delivered pages name a data version. ESI answers a 304 with the Last-Modified of the day the page
    // last changed, so an unchanged or still cached page keeps an older date although its body is current.
    private static HashSet<DateTimeOffset> FreshVersions(List<EsiResponse> pages)
    {
        return pages
            .Where(page => page.Outcome == EsiOutcome.Updated && page.LastModified is not null)
            .Select(page => page.LastModified!.Value)
            .ToHashSet();
    }
}
