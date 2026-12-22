using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// One broker fee, negative, or a GM refund of one, positive, for the list of fees. <see cref="Running"/> is the part that
/// counts on its day; the rest went to the units the order traded. <see cref="Kind"/> is null for a refund.
/// </summary>
public sealed record TradeFeeRow(
    DateTimeOffset At,
    DateTime SlotStart,
    string CharacterName,
    string ItemName,
    OrderFeeKind? Kind,
    long? Quantity,
    decimal Paid,
    decimal Running);
