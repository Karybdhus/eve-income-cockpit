namespace EveIncomeCockpit.App.Contracts;

/// <summary>
/// What the contract page sums for one period: sales paid in it (to the own corp or anyone else) and the value
/// still offered now, courier rewards earned, and the running costs of contracts: fees plus rewards paid for
/// courier jobs given to others. Collateral received for a failed courier job is shown, but it is no gain.
/// </summary>
public sealed record ContractTotals(
    decimal SalesPaid,
    decimal SalesPending,
    decimal CourierRewards,
    decimal ContractFees,
    decimal CourierRewardsPaid,
    decimal CollateralReceived,
    int PendingCount,
    int PaymentConflicts,
    int ItemsUnknown)
{
    /// <summary>Fees and paid courier rewards together, negative.</summary>
    public decimal Costs => ContractFees - CourierRewardsPaid;
}
