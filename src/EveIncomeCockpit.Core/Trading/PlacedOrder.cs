namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// One version of a personal market order: placing it and every later price change re-issue it with a new
/// <see cref="Issued"/> time, and each version is charged its own broker fee in that second.
/// </summary>
public sealed record PlacedOrder(
    long CharacterId,
    long OrderId,
    DateTimeOffset Issued,
    int TypeId,
    long LocationId,
    bool IsBuy,
    decimal Price,
    long VolumeTotal);
