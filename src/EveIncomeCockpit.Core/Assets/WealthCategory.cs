namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// The slices of the wealth overview. Pending sell orders are not a slice: they are not secured wealth.
/// </summary>
public enum WealthCategory
{
    Wallet,
    BuyOrderEscrow,
    Ships,
    Modules,
    RawMaterials,
    Other,
}
