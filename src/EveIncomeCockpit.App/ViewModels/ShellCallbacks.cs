using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Theming;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// What the shell asks the application to do: apply a theme, or switch the language and rebuild the UI.
/// </summary>
public sealed record ShellCallbacks(Action<ThemePalette> ApplyTheme, Action<UiLanguage> ChangeLanguage);
