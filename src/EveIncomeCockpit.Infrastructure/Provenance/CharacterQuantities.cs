namespace EveIncomeCockpit.Infrastructure.Provenance;

/// <summary>
/// The item quantities of one character at one measured moment, per type.
/// </summary>
public sealed record CharacterQuantities(string CharacterId, DateTimeOffset At, bool IsOpening, IReadOnlyDictionary<int, long> ByType);
