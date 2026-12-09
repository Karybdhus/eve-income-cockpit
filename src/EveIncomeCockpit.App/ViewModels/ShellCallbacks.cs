using EveIncomeCockpit.App.Localization;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// What the shell asks the application to do: apply a theme by its id, or switch the language and rebuild the UI.
/// </summary>
public sealed record ShellCallbacks(Action<string> ApplyTheme, Action<UiLanguage> ChangeLanguage);
