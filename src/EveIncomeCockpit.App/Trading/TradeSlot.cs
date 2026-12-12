namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// Trading of one chart column (an hour, day or week), split the way the money moved: what the goods earned over
/// their price paid, the sales tax, and the broker fees (the sell and buy orders' listing fees and the running fees
/// for order changes). All three are the purchased units' part only; their sum is the trading profit.
/// </summary>
public sealed record TradeSlot(DateTime Start, decimal Margin, decimal SalesTax, decimal BrokerFees)
{
    public decimal Net => Margin + SalesTax + BrokerFees;
}
