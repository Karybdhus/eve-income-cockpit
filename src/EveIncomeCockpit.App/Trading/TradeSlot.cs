namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// Trading of one chart column (an hour, day or week), split the way the money moved: what the goods earned over
/// their price paid, the sales tax, the broker fees (listing fees of the units sold and price changes) and the
/// listing fees of units not traded yet. Tax and fees of sales are the purchased units' part only; the sum of all is
/// the trading profit.
/// </summary>
public sealed record TradeSlot(DateTime Start, decimal Margin, decimal SalesTax, decimal BrokerFees)
{
    /// <summary>Listing fees paid for units no one has bought or sold yet, negative.</summary>
    public decimal OpenListingFees { get; init; }

    public decimal Net => Margin + SalesTax + BrokerFees + OpenListingFees;
}
