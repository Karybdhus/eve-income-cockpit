using EveIncomeCockpit.App.Updates;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Updates;

public sealed class InstalledVersionLogTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly InstalledVersionLog _log;

    public InstalledVersionLogTests()
    {
        var clock = new FixedTimeProvider();
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _log = new InstalledVersionLog(new AppSettingsStore(_database.FilePath, clock));
    }

    [Fact]
    public void First_start_reports_nothing()
    {
        Assert.Null(_log.RecordStart("0.2.1"));
    }

    [Fact]
    public void Start_with_a_new_version_reports_it_once()
    {
        _log.RecordStart("0.2.1");

        Assert.Equal("0.2.2", _log.RecordStart("0.2.2"));
        Assert.Null(_log.RecordStart("0.2.2"));
    }

    public void Dispose()
    {
        _database.Dispose();
    }
}
