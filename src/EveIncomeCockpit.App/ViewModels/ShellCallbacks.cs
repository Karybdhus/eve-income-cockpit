using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Updates;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// What the shell asks the application to do: apply a theme by its id, switch the language and rebuild the UI, or
/// update the test app to the newest local build.
/// </summary>
public sealed record ShellCallbacks(
    Action<string> ApplyTheme,
    Action<UiLanguage> ChangeLanguage,
    Func<Task<UpdateResult>>? UpdateTestBuild = null);
