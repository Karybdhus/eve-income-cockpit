namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// ESI answered, but the data failed validation. The message names the problem, never raw data.
/// </summary>
public sealed class SyncImportException : Exception
{
    public SyncImportException()
    {
    }

    public SyncImportException(string message)
        : base(message)
    {
    }

    public SyncImportException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
