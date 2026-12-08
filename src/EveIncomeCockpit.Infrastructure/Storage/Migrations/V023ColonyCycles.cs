namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Factory output follows from when each pin last started a cycle and what an extractor yields per cycle. Colonies
// stored before have no cycle data until their next read, so their factory state stays unknown instead of idle.
internal static class V023ColonyCycles
{
    public static Migration Migration { get; } = new(
        Version: 23,
        Name: "Colony cycles",
        Statements:
        [
            "ALTER TABLE colonies ADD COLUMN cycles_known INTEGER NOT NULL DEFAULT 0;",
            "ALTER TABLE colony_pins ADD COLUMN last_cycle_start TEXT;",
            "ALTER TABLE colony_pins ADD COLUMN extractor_cycle_seconds INTEGER;",
            "ALTER TABLE colony_pins ADD COLUMN extractor_quantity INTEGER;",
        ]);
}
