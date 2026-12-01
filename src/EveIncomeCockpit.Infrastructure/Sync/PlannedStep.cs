using EveIncomeCockpit.Core.Sync;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// A step decided before the run starts: pending, or already known as scope missing.
/// </summary>
public sealed record PlannedStep(string CharacterId, string SourceId, SyncStepStatus Status);
