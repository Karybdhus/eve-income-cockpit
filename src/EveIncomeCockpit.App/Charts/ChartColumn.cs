namespace EveIncomeCockpit.App.Charts;

/// <summary>One value of a course chart and the local start of its column.</summary>
public sealed record ChartColumn(DateTime Start, decimal Value);
