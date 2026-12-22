using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// What tells an opening scan apart from the stock at the start of the history: market transactions and contract
/// goods of the own characters, mined ore, industry output, when the order each sale filled was first placed, and when each order was first placed.
/// </summary>
public sealed record OpeningEvidence(
    IReadOnlyList<WalletTransaction> Transactions,
    IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> OrderPlacedByTransaction,
    IReadOnlyDictionary<(long CharacterId, long OrderId), DateTimeOffset> OrderFirstPlaced,
    IReadOnlyList<CharacterItemFlow> ContractFlows)
{
    /// <summary>Ore an own character mined, dated at the start of its day: proven own production, not opening stock.</summary>
    public IReadOnlyList<CharacterItemFlow> MinedFlows { get; init; } = [];

    /// <summary>Output of delivered own industry jobs, dated at delivery: proven own production, not opening stock.</summary>
    public IReadOnlyList<CharacterItemFlow> ProducedFlows { get; init; } = [];

    /// <summary>Units in sell orders at a character's first scan that were closed since without selling them.</summary>
    public IReadOnlyDictionary<(long Owner, int TypeId), long> ListedOnClosedOrders { get; init; } = new Dictionary<(long, int), long>();
}
