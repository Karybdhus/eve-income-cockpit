using EveIncomeCockpit.App.Updates;

namespace EveIncomeCockpit.Tests.Updates;

public sealed class StaticDataRefreshTests
{
    private int _downloads;
    private int _changes;
    private readonly List<Exception> _logged = [];

    [Fact]
    public async Task Current_data_is_not_downloaded_again()
    {
        var refresh = Refresh(_ => Task.FromResult<long?>(null), Record);

        Assert.False(await refresh.RunAsync(null, CancellationToken.None));
        Assert.Equal(0, _downloads);
        Assert.Equal(0, _changes);
    }

    // The CEO asked for no question at all (2026-12-13): newer data is installed as part of the sync.
    [Fact]
    public async Task Newer_data_is_installed_without_asking_and_pages_recompute()
    {
        var refresh = Refresh(_ => Task.FromResult<long?>(3_772_124), Record);

        Assert.True(await refresh.RunAsync(null, CancellationToken.None));
        Assert.Equal(1, _downloads);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public async Task A_failed_download_is_logged_and_keeps_the_data_in_use()
    {
        var refresh = Refresh(_ => Task.FromResult<long?>(3_772_124), (_, _) => throw new HttpRequestException("offline"));

        Assert.False(await refresh.RunAsync(null, CancellationToken.None));
        Assert.Single(_logged);
        Assert.Equal(0, _changes);
    }

    private StaticDataRefresh Refresh(Func<CancellationToken, Task<long?>> newer, Func<IProgress<int>?, CancellationToken, Task<long>> download)
    {
        return new StaticDataRefresh(newer, download, () => _changes++, _logged.Add);
    }

    private Task<long> Record(IProgress<int>? progress, CancellationToken cancellationToken)
    {
        _downloads++;

        return Task.FromResult(3_772_125L);
    }
}
