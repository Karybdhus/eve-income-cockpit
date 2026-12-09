using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Tests.Storage;

using static EveIncomeCockpit.Tests.Industry.IndustrySamples;

namespace EveIncomeCockpit.Tests.Industry;

public sealed class StructureFactorTests : IDisposable
{
    private const int SotiyoType = 35827;

    private static readonly DateTimeOffset Day = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();

    [Fact]
    public void An_npc_station_has_no_bonus_and_a_structure_without_profile_counts_without_rigs()
    {
        Assert.Equal(new MaterialFactorChoice(1m, false), StructureFactor.Of(Job(1, Day, station: NpcStation), [], null));
        Assert.Equal(new MaterialFactorChoice(0.99m, true), StructureFactor.Of(Job(1, Day), [], SotiyoType));
        Assert.Equal(new MaterialFactorChoice(1m, true), StructureFactor.Of(Job(1, Day), [], null));
    }

    [Fact]
    public void A_profile_for_the_product_wins_over_one_for_all_products()
    {
        var revisions = new[] { Profile("all", 0.96m, Day.AddDays(-10), Day.AddDays(-10)), Profile("ships", 0.94842m, Day.AddDays(-10), Day.AddDays(-10), 2001) };

        Assert.Equal(0.94842m, StructureFactor.Of(Job(1, Day), revisions, SotiyoType).Factor);
        Assert.Equal(0.96m, StructureFactor.Of(Job(2, Day, product: 3001), revisions, SotiyoType).Factor);
    }

    [Fact]
    public void A_profile_starting_after_the_job_falls_back_to_the_default_and_two_equal_profiles_leave_it_unknown()
    {
        Assert.Equal(new MaterialFactorChoice(0.99m, true), StructureFactor.Of(Job(1, Day), [Profile("late", 0.95m, Day.AddDays(1), Day.AddDays(1))], SotiyoType));
        Assert.Equal(new MaterialFactorChoice(null, false),
            StructureFactor.Of(Job(1, Day), [Profile("a", 0.95m, Day.AddDays(-1), Day.AddDays(-1)), Profile("b", 0.96m, Day.AddDays(-1), Day.AddDays(-1))], SotiyoType));
    }

    // The user corrects the factor afterwards with a back-dated revision: the finished job keeps what it ran with.
    [Fact]
    public void A_revision_saved_after_a_job_finished_never_rewrites_it()
    {
        var first = Profile("s", 0.95m, Day.AddDays(-10), Day.AddDays(-10));
        var corrected = first with { Revision = 2, MaterialFactor = 0.94m, SavedAt = Day.AddDays(5) };

        Assert.Equal(0.95m, StructureFactor.Of(Job(1, Day), [first, corrected], SotiyoType).Factor);
        Assert.Equal(0.94m, StructureFactor.Of(Job(2, Day, status: IndustryJobStatus.Active), [first, corrected], SotiyoType).Factor);
    }

    [Fact]
    public void Saving_adds_revisions_and_archiving_ends_the_profile_from_now_on()
    {
        var clock = new MovableClock(Day);
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        var store = new StructureProfileStore(_database.FilePath, clock);

        var id = store.Save(Profile(string.Empty, 0.95m, Day, Day, 2001) with { Details = new StructureDetails("Kino", "Sotiyo", "ME T2", string.Empty) });
        clock.Now = Day.AddDays(2);
        store.Save(store.Current().Single() with { MaterialFactor = 0.94842m, ValidFrom = Day.AddDays(2) });
        clock.Now = Day.AddDays(4);
        store.Archive(id);

        Assert.Empty(store.Current());
        Assert.Equal([1, 2, 3], store.Revisions().Select(revision => revision.Revision));
        Assert.Equal("Kino", store.Revisions()[0].Details.System);
        Assert.Equal(0.94842m, StructureFactor.Of(Job(1, Day.AddDays(3)), store.Revisions(), SotiyoType).Factor);
        Assert.True(StructureFactor.Of(Job(2, Day.AddDays(5)), store.Revisions(), SotiyoType).IsDefault);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private sealed class MovableClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }
    }
}
