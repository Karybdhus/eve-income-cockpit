namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// One local calendar day of trading: revenue and the known profit of its sales.
/// </summary>
public sealed record TradeDay(DateOnly Day, decimal Revenue, decimal Profit);
