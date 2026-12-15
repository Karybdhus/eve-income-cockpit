namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// A lot: a quantity of one item type that came in at one moment from one source. The unit cost is null
/// when it is unknown (a mixed contract, opening stock without any price), which is never the same as free;
/// a drop has a known cost of 0. The pool says which sales may use it: <see cref="LotPools.Shared"/> for every
/// character, otherwise only sales of the same pool.
/// </summary>
public sealed record Acquisition(string SourceId, int TypeId, long Quantity, decimal? UnitCost, DateTimeOffset At, LotOrigin Origin)
{
    public string Pool { get; init; } = LotPools.Shared;

    /// <summary>The character known to hold the lot, or null when that is not known (purchases say it by their pool).</summary>
    public long? Holder { get; init; }

    /// <summary>For an industry lot: its cost is only known once FIFO has priced the materials its job consumed.</summary>
    public ProductionCost? Production { get; init; }
}
