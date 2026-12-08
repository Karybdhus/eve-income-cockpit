using EveIncomeCockpit.Infrastructure.Esi;

namespace EveIncomeCockpit.Tests.Esi;

public sealed class EsiPagingAndPacingTests : IDisposable
{
    private static readonly DateTimeOffset Version1 = new(2026, 12, 1, 11, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Version2 = new(2026, 12, 1, 11, 5, 0, TimeSpan.Zero);

    private readonly EsiFixture _esi = new();

    private static EsiRequest Orders => new("/characters/90000001/orders/history", "char-market", "90000001");

    [Fact]
    public async Task All_pages_of_one_version_are_read()
    {
        _esi.Server.Reply(() => Page("[1]", pages: 3, Version1));
        _esi.Server.Reply(() => Page("[2]", pages: 3, Version1));
        _esi.Server.Reply(() => Page("[3]", pages: 3, Version1));

        var pages = await _esi.Pages.ReadAllAsync(Orders, TestContext.Current.CancellationToken);

        Assert.Equal(["[1]", "[2]", "[3]"], pages.Select(page => page.Body));
        Assert.EndsWith("?page=3", _esi.Server.Requests[2].RequestUri!.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pages_of_different_versions_are_rejected()
    {
        _esi.Server.Reply(() => Page("[1]", pages: 2, Version1));
        _esi.Server.Reply(() => Page("[2]", pages: 2, Version2));

        var error = await Assert.ThrowsAsync<EsiException>(
            () => _esi.Pages.ReadAllAsync(Orders, TestContext.Current.CancellationToken));

        Assert.Equal(EsiErrorKind.InconsistentPages, error.Kind);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(1)]
    [InlineData(0)]
    public async Task A_page_confirmed_with_304_belongs_to_the_version_of_its_freshly_read_siblings(int namedVersion)
    {
        DateTimeOffset? unchangedVersion = namedVersion switch { 2 => Version2, 1 => Version1, _ => null };
        _esi.Server.Reply(() => Page("[1]", pages: 2, Version1));
        _esi.Server.Reply(() => Page("[2]", pages: 2, Version1));
        _esi.Server.Reply(() => Unchanged(unchangedVersion));
        _esi.Server.Reply(() => Page("[2b]", pages: 2, Version2));
        _esi.Server.Reply(() => Unchanged(unchangedVersion));
        _esi.Server.Reply(() => Unchanged(Version2));

        await _esi.Pages.ReadAllAsync(Orders, TestContext.Current.CancellationToken);
        _esi.Clock.Advance(TimeSpan.FromMinutes(10));
        var pages = await _esi.Pages.ReadAllAsync(Orders, TestContext.Current.CancellationToken);
        var confirmed = await _esi.Pages.ReadAllAsync(Orders, TestContext.Current.CancellationToken);

        Assert.Equal(["[1]", "[2b]"], pages.Select(page => page.Body));
        Assert.Equal(["[1]", "[2b]"], confirmed.Select(page => page.Body));
        Assert.Equal(6, _esi.Server.Requests.Count);
    }

    [Fact]
    public async Task A_changed_page_count_is_rejected()
    {
        _esi.Server.Reply(() => Page("[1]", pages: 2, Version1));
        _esi.Server.Reply(() => Page("[2]", pages: 3, Version1));
        _esi.Server.Reply(() => Page("[3]", pages: 3, Version1));

        var error = await Assert.ThrowsAsync<EsiException>(
            () => _esi.Pages.ReadAllAsync(Orders, TestContext.Current.CancellationToken));

        Assert.Equal(EsiErrorKind.InconsistentPages, error.Kind);
    }

    [Fact]
    public async Task Contract_calls_of_one_character_are_spaced_out()
    {
        for (var i = 0; i < 3; i++)
        {
            _esi.Server.Reply(() => EsiFixture.Json("[]"));
        }

        await Get(new EsiRequest("/characters/90000001/contracts", "char-contract", "90000001"));
        await Get(new EsiRequest("/corporations/98000001/contracts", "corp-contract", "90000001"));
        await Get(EsiFixture.Wallet);

        Assert.Equal([TimeSpan.FromMilliseconds(600)], _esi.Delays);
    }

    [Theory]
    [InlineData("/characters/1/contracts", true)]
    [InlineData("/characters/1/contracts/5/items", true)]
    [InlineData("/corporations/2/contracts", true)]
    [InlineData("/contracts/public/10000002", false)]
    [InlineData("/characters/1/wallet", false)]
    public void Only_character_and_corporation_contracts_are_paced(string path, bool paced)
    {
        Assert.Equal(paced, EsiPacer.Applies(path));
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private Task<EsiResponse> Get(EsiRequest request)
    {
        return _esi.Client.GetAsync(request, TestContext.Current.CancellationToken);
    }

    private static HttpResponseMessage Unchanged(DateTimeOffset? lastModified)
    {
        var response = EsiFixture.Json(string.Empty, System.Net.HttpStatusCode.NotModified);
        response.Content.Headers.LastModified = lastModified;

        return response;
    }

    private static HttpResponseMessage Page(string body, int pages, DateTimeOffset lastModified)
    {
        var response = EsiFixture.Json(body);
        response.Headers.Add("X-Pages", pages.ToString(System.Globalization.CultureInfo.InvariantCulture));
        response.Content.Headers.LastModified = lastModified;

        return response;
    }
}
