using EveIncomeCockpit.Core.Buyback;

namespace EveIncomeCockpit.Tests.Buyback;

public sealed class AppraisalLinkTests
{
    [Theory]
    [InlineData("Buyback https://janice.e-351.com/a/mg6Zuw thanks", "mg6Zuw")]
    [InlineData("(https://janice.e-351.com/a/mg6Zuw/).", "mg6Zuw")]
    [InlineData("<a href=\"https://janice.e-351.com/a/mg6Zuw\">link</a>", "mg6Zuw")]
    [InlineData("https://janice.e-351.com/a/mg6Zuw and again https://JANICE.e-351.com/a/mg6Zuw", "mg6Zuw")]
    [InlineData("https://janice.e-351.com/a/mg6Zuw&amp;x", null)]
    public void One_distinct_link_on_the_exact_host_gives_its_code(string text, string? code)
    {
        var link = AppraisalLink.Find(text);

        Assert.Equal(code, link.Code);
    }

    [Theory]
    [InlineData("no link at all")]
    [InlineData("http://janice.e-351.com/a/mg6Zuw")]
    [InlineData("https://janice.e-351.com.evil.example/a/mg6Zuw")]
    [InlineData("https://user@janice.e-351.com/a/mg6Zuw")]
    [InlineData("https://janice.e-351.com:8443/a/mg6Zuw")]
    [InlineData("https://janice.e-351.com/redirect?to=/a/mg6Zuw")]
    public void Look_alike_or_insecure_links_are_no_appraisal(string text)
    {
        Assert.Equal(AppraisalLinkKind.None, AppraisalLink.Find(text).Kind);
    }

    [Fact]
    public void Two_different_appraisals_are_never_one()
    {
        var link = AppraisalLink.Find("https://janice.e-351.com/a/aaa https://janice.e-351.com/a/bbb");

        Assert.Equal((AppraisalLinkKind.Several, null), (link.Kind, link.Code));
    }
}
