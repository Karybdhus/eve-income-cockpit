namespace EveIncomeCockpit.App.ViewModels.Assets;

/// <summary>
/// One entry of a filter list; a null key means "all".
/// </summary>
public sealed record FilterOptionViewModel(string? Key, string Label);
