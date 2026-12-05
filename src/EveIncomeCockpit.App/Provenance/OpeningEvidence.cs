using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// What tells an opening scan apart from the stock at the start of the history: market transactions and contract
/// goods of the own characters, when the order each sale filled was first placed, and when each order was first placed.
/// </summary>
public sealed record OpeningEvidence(
    IReadOnlyList<WalletTransaction> Transactions,
    IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> OrderPlacedByTransaction,
    IReadOnlyDictionary<(long CharacterId, long OrderId), DateTimeOffset> OrderFirstPlaced,
    IReadOnlyList<CharacterItemFlow> ContractFlows);
