namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// The separately measured parts of wealth. A part that was not measured makes the total unknown.
/// </summary>
public enum WealthPart
{
    Wallet,
    Assets,
    BuyOrders,
    SellOrders,
}
