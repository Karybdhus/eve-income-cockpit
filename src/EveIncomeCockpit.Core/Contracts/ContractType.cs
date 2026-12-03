namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// The contract kinds ESI reports. Anything else ESI may add later is <see cref="Unknown"/>.
/// </summary>
public enum ContractType
{
    Unknown,
    ItemExchange,
    Auction,
    Courier,
    Loan,
}
