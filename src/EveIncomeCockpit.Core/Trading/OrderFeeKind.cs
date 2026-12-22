namespace EveIncomeCockpit.Core.Trading;

/// <summary>What a broker fee was paid for.</summary>
public enum OrderFeeKind
{
    NewSellOrder,
    NewBuyOrder,
    PriceChange,

    /// <summary>No known order was issued in the second of the fee.</summary>
    Unknown,
}
