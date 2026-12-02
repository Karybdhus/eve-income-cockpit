using EveIncomeCockpit.App.Localization;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// One entry of the language selection, named in its own language.
/// </summary>
public sealed record LanguageOptionViewModel(UiLanguage Language, string Name);
