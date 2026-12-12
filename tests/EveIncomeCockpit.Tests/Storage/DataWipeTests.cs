using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class DataWipeTests
{
    [Fact]
    public void A_scheduled_wipe_deletes_personal_data_at_the_next_start_and_keeps_game_data()
    {
        using var database = new TemporaryDatabase();
        Directory.CreateDirectory(database.BackupFolder);
        File.WriteAllText(Path.Combine(database.BackupFolder, "cockpit-backup.sqlite"), "x");
        File.WriteAllText(Path.Combine(database.Folder, "restore-pending.txt"), "x");
        File.WriteAllText(Path.Combine(database.Folder, "recipes.tsv"), "x");
        File.WriteAllText(database.FilePath, "x");
        var wipe = new DataWipe(database.FilePath);

        wipe.Schedule();
        var wiped = wipe.ApplyPending();

        Assert.True(wiped);
        Assert.False(File.Exists(database.FilePath));
        Assert.False(Directory.Exists(database.BackupFolder));
        Assert.False(File.Exists(Path.Combine(database.Folder, "restore-pending.txt")));
        Assert.True(File.Exists(Path.Combine(database.Folder, "recipes.tsv")));
        Assert.False(wipe.IsPending);
    }

    [Fact]
    public void Without_a_schedule_or_after_a_cancel_nothing_is_deleted()
    {
        using var database = new TemporaryDatabase();
        File.WriteAllText(database.FilePath, "x");
        var wipe = new DataWipe(database.FilePath);

        Assert.False(wipe.ApplyPending());

        wipe.Schedule();
        wipe.Cancel();

        Assert.False(wipe.ApplyPending());
        Assert.True(File.Exists(database.FilePath));
    }
}
