using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Income;

/// <summary>A report that a page loads for the period chosen in its period bar.</summary>
public interface IPeriodReport<out TResult>
{
    TimeProvider Clock { get; }

    /// <summary>The oldest and newest stored data the period bar offers, or null before anything was synced.</summary>
    (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange();

    TResult Load(ReportingPeriod period);
}
