namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// One stored asset scan: when ESI's data was observed and when it was last confirmed unchanged.
/// </summary>
public sealed record AssetScan(long ScanId, DateTimeOffset ObservedAt, DateTimeOffset ConfirmedAt, bool IsOpening);
