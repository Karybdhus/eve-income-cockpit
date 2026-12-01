namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// Shown instead of the app when startup must stop, e.g. a database from a newer version.
/// </summary>
public sealed class StartupErrorViewModel(string message) : ViewModelBase
{
    public string Message { get; } = message;
}
