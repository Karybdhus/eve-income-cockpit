namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// A page whose module is not built yet. Says honestly what will appear here and when.
/// </summary>
public sealed class PlaceholderPageViewModel(string title, string note) : ViewModelBase
{
    public string Title { get; } = title;

    public string Note { get; } = note;
}
