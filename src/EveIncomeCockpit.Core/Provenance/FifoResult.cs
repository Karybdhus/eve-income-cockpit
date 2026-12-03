namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Every sale with the lots it used, and the lots (or rest of lots) no sale has used yet.
/// </summary>
public sealed record FifoResult(IReadOnlyList<DisposalCover> Covers, IReadOnlyList<Acquisition> Remaining);
