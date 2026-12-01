namespace EveIncomeCockpit.Infrastructure.Storage;

public sealed record MigrationResult(int FromVersion, int ToVersion, string? BackupPath);
