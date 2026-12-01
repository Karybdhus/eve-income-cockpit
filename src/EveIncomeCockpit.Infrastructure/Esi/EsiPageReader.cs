namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Reads every page of a paginated route. All pages must belong to the same data version
/// (same page count and Last-Modified); a mixed set is rejected instead of being imported.
/// </summary>
public sealed class EsiPageReader(EsiClient client)
{
    public async Task<IReadOnlyList<EsiResponse>> ReadAllAsync(EsiRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var first = await client.GetAsync(request.WithPage(1), cancellationToken).ConfigureAwait(false);
        var pages = new List<EsiResponse> { first };

        // The whole batch is read before validation, so a retry waits for every conflicting cache page at once.
        for (var page = 2; page <= first.Pages; page++)
        {
            pages.Add(await client.GetAsync(request.WithPage(page), cancellationToken).ConfigureAwait(false));
        }

        EnsureSameVersion(pages);

        return pages;
    }

    private static void EnsureSameVersion(List<EsiResponse> pages)
    {
        var first = pages[0];
        var pageCountChanged = pages.Exists(page => page.Pages != first.Pages);
        var versionChanged = pages.Exists(page =>
            first.LastModified is not null && page.LastModified is not null && page.LastModified != first.LastModified);

        if (pageCountChanged || versionChanged)
        {
            var retryAt = pages.Max(page => page.ExpiresAt);
            throw new EsiException(EsiErrorKind.InconsistentPages, "ESI pages belong to different data versions; retry later.", retryAt);
        }
    }
}
