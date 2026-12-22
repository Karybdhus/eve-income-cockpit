using System.Net;
using System.Text;

namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Receives the single SSO redirect on localhost and returns the authorization code.
/// Requests with a wrong path or state are rejected and the listener keeps waiting. The app supplies the page shown
/// after the login, so it can follow the active theme and language.
/// </summary>
public sealed class LoopbackCallback(SsoOptions options, Func<string>? donePage = null) : IAuthorizationCodeSource
{
    private const string PlainDonePage =
        "<!doctype html><meta charset=\"utf-8\"><title>Eve Income Cockpit</title>"
        + "<p>Login complete. You can close this window and return to the app.</p>";

    public async Task<string> WaitForCodeAsync(string expectedState, CancellationToken cancellationToken)
    {
        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://localhost:{options.CallbackPort}{options.CallbackPath}/");
        Start(listener);

        using var stop = cancellationToken.Register(listener.Stop);

        while (true)
        {
            var context = await NextRequestAsync(listener, cancellationToken).ConfigureAwait(false);
            var code = AcceptedCode(context.Request, expectedState);
            await RespondAsync(context.Response, code is null ? HttpStatusCode.BadRequest : HttpStatusCode.OK)
                .ConfigureAwait(false);

            if (code is not null)
            {
                return code;
            }
        }
    }

    // The released and the test app share the registered port, which is only taken while one of them logs in.
    private static void Start(HttpListener listener)
    {
        try
        {
            listener.Start();
        }
        catch (HttpListenerException)
        {
            throw new SsoException("The login port is in use. Finish or cancel the login in the other app first.");
        }
    }

    // Cancelling stops the listener; if that happens before or while waiting, the listener throws its own
    // errors, which mean nothing but the cancellation.
    private static async Task<HttpListenerContext> NextRequestAsync(HttpListener listener, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            return await listener.GetContextAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (cancellationToken.IsCancellationRequested
            && error is InvalidOperationException or HttpListenerException or ObjectDisposedException)
        {
            throw new OperationCanceledException(cancellationToken);
        }
    }

    private string? AcceptedCode(HttpListenerRequest request, string expectedState)
    {
        var pathMatches = string.Equals(request.Url?.AbsolutePath.TrimEnd('/'), options.CallbackPath, StringComparison.Ordinal);
        var state = request.QueryString["state"];
        var code = request.QueryString["code"];

        return pathMatches && string.Equals(state, expectedState, StringComparison.Ordinal) && !string.IsNullOrEmpty(code)
            ? code
            : null;
    }

    private async Task RespondAsync(HttpListenerResponse response, HttpStatusCode status)
    {
        var page = donePage?.Invoke() ?? PlainDonePage;
        var body = Encoding.UTF8.GetBytes(status == HttpStatusCode.OK ? page : "Invalid login callback.");
        response.StatusCode = (int)status;
        response.ContentType = status == HttpStatusCode.OK ? "text/html; charset=utf-8" : "text/plain; charset=utf-8";
        response.ContentLength64 = body.Length;
        await response.OutputStream.WriteAsync(body).ConfigureAwait(false);
        response.Close();
    }
}
