namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// One broker fee (with its SCC surcharge) as it was paid for one order, negative. <see cref="Traded"/> is the part
/// its traded units carry: it lowers the profit of the sales or belongs to the purchase price. The rest is a running
/// cost on the day it was paid.
/// </summary>
public sealed record OrderFee(long CharacterId, DateTimeOffset At, OrderFeeKind Kind, PlacedOrder? Order, decimal Paid, decimal Traded)
{
    public decimal Running => Paid - Traded;
}
