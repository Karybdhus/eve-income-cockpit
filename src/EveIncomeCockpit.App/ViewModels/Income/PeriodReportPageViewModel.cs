using EveIncomeCockpit.App.Income;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// A page with a period bar: every period change loads the report in the background and applies the newest result.
/// The derived page calls <see cref="Load"/> (or <see cref="Refresh"/>) at the end of its constructor, once the
/// tables that <see cref="Apply"/> fills exist.
/// </summary>
public abstract class PeriodReportPageViewModel<TResult> : ViewModelBase, ILoadingPage, IRefreshOnShow
{
    private readonly IPeriodReport<TResult> _report;

    protected PeriodReportPageViewModel(IPeriodReport<TResult> report)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
    }

    public PageLoader Loader { get; } = new();

    public PeriodSelectorViewModel Period { get; }

    /// <summary>Called when the page is shown, e.g. after a sync: new months may have appeared.</summary>
    public virtual void Refresh()
    {
        Period.UpdateStoredRange(_report.StoredRange());
        Load();
    }

    protected void Load()
    {
        var period = Period.Current();
        Loader.Run(() => _report.Load(period), Apply);
    }

    protected abstract void Apply(TResult result);
}
