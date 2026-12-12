namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// A page whose report loads in the background; the shell shows a loading bar while it runs.
/// </summary>
public interface ILoadingPage
{
    PageLoader Loader { get; }
}
