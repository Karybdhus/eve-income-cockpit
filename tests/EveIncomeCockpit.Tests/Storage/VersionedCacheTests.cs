using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class VersionedCacheTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly DataVersion _version = new();
    private readonly OpenDatabase _open;
    private int _builds;

    public VersionedCacheTests()
    {
        _database.Execute("CREATE TABLE notes (text TEXT);");
        _open = new OpenDatabase(_database.FilePath, _version);
    }

    [Fact]
    public void An_unchanged_database_returns_the_kept_result()
    {
        var cache = new VersionedCache<string>(_version);

        var first = cache.Get([1, 2], Build);
        var second = cache.Get([2, 1], Build);

        Assert.Same(first, second);
        Assert.Equal(1, _builds);
    }

    [Fact]
    public async Task A_caller_that_comes_during_a_build_waits_for_it_instead_of_building_again()
    {
        var cache = new VersionedCache<string>(_version);
        using var building = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();

        var first = Task.Run(() => cache.Get([1], () =>
        {
            building.Set();
            release.Wait(TestContext.Current.CancellationToken);

            return Build();
        }));
        building.Wait(TestContext.Current.CancellationToken);
        var second = Task.Run(() => cache.Get([1], Build));
        await Task.Delay(50, TestContext.Current.CancellationToken);
        release.Set();

        Assert.Same(await first, await second);
        Assert.Equal(1, _builds);
    }

    [Fact]
    public void A_commit_from_another_connection_builds_again()
    {
        var cache = new VersionedCache<string>(_version);
        cache.Get([1], Build);

        _database.Execute("INSERT INTO notes VALUES ('sync');");
        cache.Get([1], Build);

        Assert.Equal(2, _builds);
    }

    [Fact]
    public void Other_characters_or_new_static_data_build_again()
    {
        var cache = new VersionedCache<string>(_version);
        cache.Get([1], Build);

        cache.Get([1, 2], Build);
        _version.Bump();
        cache.Get([1, 2], Build);

        Assert.Equal(3, _builds);
    }

    [Fact]
    public void Without_a_held_connection_nothing_is_kept()
    {
        var cache = new VersionedCache<string>(new DataVersion());

        cache.Get([1], Build);
        cache.Get([1], Build);

        Assert.Equal(2, _builds);
    }

    public void Dispose()
    {
        _open.Dispose();
        _database.Dispose();
    }

    private string Build()
    {
        _builds++;

        return $"result {_builds}";
    }
}
