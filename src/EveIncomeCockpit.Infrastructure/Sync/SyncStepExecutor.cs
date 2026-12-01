using System.Text.Json;

using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// Runs one source for one character and turns its outcome into a step state.
/// Each failure kind keeps its own status, so the user sees whether to wait, reconnect or report a bug.
/// </summary>
public sealed class SyncStepExecutor(SyncRunStore store)
{
    public async Task<SyncStepStatus> ExecuteAsync(
        SyncStep step,
        ISyncSource source,
        SyncSourceContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(source);

        Update(step, new SyncStepUpdate(SyncStepStatus.Running));
        var outcome = await RunSourceAsync(source, context, cancellationToken).ConfigureAwait(false);
        Update(step, outcome);

        return outcome.Status;
    }

    private static async Task<SyncStepUpdate> RunSourceAsync(
        ISyncSource source,
        SyncSourceContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await source.RunAsync(context, cancellationToken).ConfigureAwait(false);

            return result.IsComplete
                ? new SyncStepUpdate(SyncStepStatus.Success)
                : new SyncStepUpdate(SyncStepStatus.Partial, Message: result.Note);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new SyncStepUpdate(SyncStepStatus.Interrupted);
        }
        catch (EsiException error)
        {
            return FromEsiError(error);
        }
        catch (SsoException error)
        {
            return new SyncStepUpdate(SyncStepStatus.AuthorizationMissing, "Authorization", error.Message);
        }
        catch (Exception error) when (error is SyncImportException or JsonException)
        {
            return new SyncStepUpdate(SyncStepStatus.Error, "ImportError", "ESI data failed validation.");
        }
    }

    private static SyncStepUpdate FromEsiError(EsiException error)
    {
        var status = error.Kind == EsiErrorKind.AuthorizationMissing
            ? SyncStepStatus.AuthorizationMissing
            : SyncStepStatus.Error;
        var kind = error.IsLocalBlock ? "LocalPause" : error.Kind.ToString();

        return new SyncStepUpdate(status, kind, error.Message, error.RetryAt);
    }

    private void Update(SyncStep step, SyncStepUpdate update)
    {
        store.UpdateStep(step.RunId, step.CharacterId, step.SourceId, update);
    }
}
