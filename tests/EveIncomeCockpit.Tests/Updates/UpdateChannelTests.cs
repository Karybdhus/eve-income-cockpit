using EveIncomeCockpit.App.Updates;

namespace EveIncomeCockpit.Tests.Updates;

public sealed class UpdateChannelTests
{
    [Theory]
    [InlineData("0.5.7", true)]
    [InlineData("0.6.0-local.20261212.1430", true)]
    [InlineData("1.0.0", false)]
    [InlineData("1.2.3-beta.1", true)]
    public void Without_a_choice_versions_before_1_0_and_installed_betas_follow_betas(string installed, bool expected)
    {
        Assert.Equal(expected, UpdateChannel.WantsBetas(chosen: null, installed));
    }

    [Theory]
    [InlineData(true, "1.0.0", true)]
    [InlineData(false, "0.5.7", false)]
    public void The_users_choice_wins(bool chosen, string installed, bool expected)
    {
        Assert.Equal(expected, UpdateChannel.WantsBetas(chosen, installed));
    }
}
