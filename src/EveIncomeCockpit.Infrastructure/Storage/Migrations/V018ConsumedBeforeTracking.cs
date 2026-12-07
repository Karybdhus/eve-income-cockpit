namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Keys used up before the first scan were charged to the day a later scan noticed them, so their cost landed in a
// tracked period although the loot they paid for is opening stock. The records are found again from scratch, now
// with those units marked apart.
internal static class V018ConsumedBeforeTracking
{
    public static Migration Migration { get; } = new(
        Version: 18,
        Name: "Consumed goods before tracking",
        Statements:
        [
            "ALTER TABLE consumed_goods ADD COLUMN before_tracking INTEGER NOT NULL DEFAULT 0 CHECK (before_tracking IN (0, 1));",
            "DELETE FROM consumed_goods;",
        ]);
}
