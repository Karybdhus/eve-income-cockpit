using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Tests.Storage;

internal static class TestMigrations
{
    public static Migration Notes { get; } = new(1, "Notes", ["CREATE TABLE notes (text TEXT NOT NULL);"]);

    public static Migration Tags { get; } = new(2, "Tags", ["CREATE TABLE tags (name TEXT NOT NULL);"]);

    public static Migration Broken { get; } = new(
        2,
        "Broken",
        ["CREATE TABLE half_done (id INTEGER);", "THIS IS NOT SQL;"]);

    public static DatabaseMigrator Migrator(params Migration[] migrations)
    {
        return new DatabaseMigrator(migrations, new DatabaseBackup(new FixedTimeProvider()));
    }
}

internal sealed class FixedTimeProvider : TimeProvider
{
    public override DateTimeOffset GetUtcNow()
    {
        return new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    }
}
