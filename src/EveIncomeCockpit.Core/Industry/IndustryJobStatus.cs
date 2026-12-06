namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// ESI's job states. Only <see cref="Delivered"/> means the output exists; active, paused and ready jobs are not
/// results yet, cancelled and reverted jobs never produce anything.
/// </summary>
public enum IndustryJobStatus
{
    Active,
    Paused,
    Ready,
    Delivered,
    Cancelled,
    Reverted,
}
