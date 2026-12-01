using EveIncomeCockpit.Infrastructure.Esi;

namespace EveIncomeCockpit.Tests.Esi;

public sealed class EsiUserAgentTests
{
    [Fact]
    public void User_agent_names_app_version_contact_and_source()
    {
        using var request = new HttpRequestMessage();

        EsiUserAgent.Apply(request.Headers, "0.1.0");

        Assert.Equal(
            "EveIncomeCockpit/0.1.0 (mad-hatter_@gmx.de; eve:Karybdhus; discord:Karybdhus; +https://github.com/Karybdhus/eve-income-cockpit)",
            request.Headers.UserAgent.ToString());
    }
}
