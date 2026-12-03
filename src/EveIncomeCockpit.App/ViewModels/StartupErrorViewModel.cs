namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// Shown instead of the app when startup must stop, e.g. a database from a newer version. The update
/// notice tells whether a newer app version was found, because that is what helps in that case.
/// </summary>
public sealed class StartupErrorViewModel(string message, UpdateNoticeViewModel updateNotice) : ViewModelBase
{
    public string Message { get; } = message;

    public UpdateNoticeViewModel UpdateNotice { get; } = updateNotice;
}
