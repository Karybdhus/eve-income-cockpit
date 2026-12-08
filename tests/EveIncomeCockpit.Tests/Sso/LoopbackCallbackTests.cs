using System.Net;
using System.Net.Sockets;

using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Tests.Sso;

public sealed class LoopbackCallbackTests
{
    [Fact]
    public async Task A_wrong_state_is_refused_and_the_matching_callback_returns_the_code()
    {
        var options = new SsoOptions("test-client-id", FreePort());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var waiting = new LoopbackCallback(options).WaitForCodeAsync("expected-state", timeout.Token);
        using var http = new HttpClient();

        var forged = await http.GetAsync(new Uri(options.CallbackUri + "?code=forged&state=other"), timeout.Token);
        var genuine = await http.GetAsync(new Uri(options.CallbackUri + "?code=real&state=expected-state"), timeout.Token);

        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        Assert.Equal(HttpStatusCode.OK, genuine.StatusCode);
        Assert.Equal("real", await waiting);
    }

    [Fact]
    public async Task The_browser_gets_the_page_the_app_supplies()
    {
        var options = new SsoOptions("test-client-id", FreePort());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var waiting = new LoopbackCallback(options, () => "<p>themed</p>").WaitForCodeAsync("state", timeout.Token);
        using var http = new HttpClient();

        var page = await http.GetStringAsync(new Uri(options.CallbackUri + "?code=real&state=state"), timeout.Token);

        Assert.Equal("<p>themed</p>", page);
        Assert.Equal("real", await waiting);
    }

    [Fact]
    public async Task Waiting_stops_when_cancelled()
    {
        var options = new SsoOptions("test-client-id", FreePort());
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new LoopbackCallback(options).WaitForCodeAsync("state", cancel.Token));
    }

    private static int FreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();

        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }
}
