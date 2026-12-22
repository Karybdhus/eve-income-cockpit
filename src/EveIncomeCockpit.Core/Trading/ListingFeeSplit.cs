using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// The listing fee share (negative) of every transaction that filled a listed order, and the broker fees that
/// remain running costs of the period: price changes, untraceable fees and the shares of units never traded.
/// </summary>
public sealed record ListingFeeSplit(
    IReadOnlyDictionary<(long Owner, long TransactionId), decimal> ByTransaction,
    IReadOnlyList<BrokerFee> Running)
{
    /// <summary>Every fee by the order it was paid for; their running parts add up to <see cref="Running"/>.</summary>
    public IReadOnlyList<OrderFee> Fees { get; init; } = [];

    public decimal ShareOf(WalletTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return ByTransaction.GetValueOrDefault((transaction.OwnerCharacterId, transaction.TransactionId));
    }
}
