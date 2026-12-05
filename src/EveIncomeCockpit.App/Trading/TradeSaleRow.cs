using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Trading;

/// <summary>One market sale of the period, for the list by time. Profit is null while its basis or tax is unknown.</summary>
public sealed record TradeSaleRow(
    DateTimeOffset At,
    string CharacterName,
    string ItemName,
    SaleKind Kind,
    long Quantity,
    decimal UnitPrice,
    decimal Revenue,
    decimal Fees,
    decimal? Profit);
