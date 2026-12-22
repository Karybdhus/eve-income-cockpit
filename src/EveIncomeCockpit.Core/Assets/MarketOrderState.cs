namespace EveIncomeCockpit.Core.Assets;

/// <summary>What became of an order. A completely filled order ends as <see cref="Expired"/>, with no units left.</summary>
public enum MarketOrderState
{
    Open,
    Cancelled,
    Expired,
}
