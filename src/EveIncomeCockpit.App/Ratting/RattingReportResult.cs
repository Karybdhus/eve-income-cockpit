using EveIncomeCockpit.Core.Ratting;

namespace EveIncomeCockpit.App.Ratting;

/// <summary>
/// The ratting page of one period. <see cref="UnsoldDropValue"/> is the Jita value of drops still owned: wealth, never
/// income; null when no drop is owned or none has a price.
/// </summary>
public sealed record RattingReportResult(
    RattingBalance Balance,
    IReadOnlyList<RattingEntryRow> Entries,
    IReadOnlyList<DropHighlight> Drops,
    IReadOnlyDictionary<NpcRank, int> KillsByRank,
    decimal? UnsoldDropValue);
