namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// One additive schema step. Statements run in a single transaction together with the version update.
/// </summary>
public sealed record Migration(int Version, string Name, IReadOnlyList<string> Statements);
