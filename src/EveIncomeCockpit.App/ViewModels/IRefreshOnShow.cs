namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// A page that reloads its data whenever it is shown, for example after a sync.
/// </summary>
public interface IRefreshOnShow
{
    void Refresh();
}
