namespace EveIncomeCockpit.Core.Trading;

/// <summary>The market actions the fee calculator estimates.</summary>
public enum FeeOperation
{
    SellOrder,
    InstantSell,
    BuyOrder,
    PriceChange,
}

/// <summary>Broker fee rate (SCC surcharge included at structures), sales tax rate and relist discount of one character at one place.</summary>
public sealed record FeeRates(decimal BrokerRate, decimal SalesTaxRate, decimal RelistDiscount);

/// <summary>
/// An estimate, never an actual value: broker fee and sales tax (0 where the action has none) and the net
/// ISK the action brings in (negative when it costs).
/// </summary>
public sealed record FeeEstimate(decimal BrokerFee, decimal SalesTax, decimal Net);

/// <summary>
/// Estimates the fees of a planned market action: a sell order pays broker fee and sales tax, selling into a
/// buy order only the tax, a buy order the broker fee on top of the price, and a price change the relist fee.
/// </summary>
public static class FeeCalculator
{
    public static FeeEstimate Estimate(FeeOperation operation, FeeRates rates, long quantity, decimal unitPrice, decimal previousUnitPrice = 0m)
    {
        ArgumentNullException.ThrowIfNull(rates);

        var value = quantity * unitPrice;
        var tax = value * rates.SalesTaxRate;

        return operation switch
        {
            FeeOperation.SellOrder => Sell(MarketFees.Listing(rates.BrokerRate, value), tax, value),
            FeeOperation.InstantSell => new FeeEstimate(0m, tax, value - tax),
            FeeOperation.BuyOrder => Cost(MarketFees.Listing(rates.BrokerRate, value), value),
            FeeOperation.PriceChange => Cost(MarketFees.Relist(rates.BrokerRate, rates.RelistDiscount, value, quantity * previousUnitPrice), 0m),
            _ => throw new ArgumentOutOfRangeException(nameof(operation)),
        };
    }

    private static FeeEstimate Sell(decimal brokerFee, decimal tax, decimal value)
    {
        return new FeeEstimate(brokerFee, tax, value - brokerFee - tax);
    }

    private static FeeEstimate Cost(decimal brokerFee, decimal value)
    {
        return new FeeEstimate(brokerFee, 0m, -(value + brokerFee));
    }
}
