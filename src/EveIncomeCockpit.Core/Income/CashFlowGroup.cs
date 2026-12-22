namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// What a journal entry did to the wallets: which kind of money came in or went out, and the money that is neither
/// (<see cref="Neutral"/>) or still waits for a decision (<see cref="Unresolved"/>).
/// </summary>
public enum CashFlowGroup
{
    MarketSales,
    ContractSales,
    Ratting,
    Incursions,

    /// <summary>ISK the game pays for activities, freelance jobs and insurance payouts, before their taxes.</summary>
    Rewards,
    OtherIncome,

    /// <summary>Goods bought on the market, by contract, in a direct trade or in an LP store; returned buy-order money reduces it.</summary>
    Purchases,

    /// <summary>Broker and contract fees, less refunded ones.</summary>
    Fees,

    /// <summary>Sales tax and the corporation taxes on bounties and rewards.</summary>
    Taxes,
    Industry,
    PlanetaryIndustry,
    CourierRewards,
    Skills,
    Donations,
    OtherExpenses,

    /// <summary>Incoming money without evidence and without a user decision; it counts once the user assigns it.</summary>
    Unresolved,

    /// <summary>Money that only changes hands: between own characters, collateral, loans and what the user marked as no income.</summary>
    Neutral,
}

public enum CashFlowSide
{
    Income,
    Expense,
    Unresolved,
    Neutral,
}
