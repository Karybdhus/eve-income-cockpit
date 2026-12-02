using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class DatabasePathTests
{
    [Fact]
    public void Without_a_custom_folder_the_database_lives_in_local_application_data()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.Equal(Path.Combine(localAppData, "EveIncomeCockpit", "cockpit.sqlite"), DatabasePath.Resolve(null));
    }

    [Fact]
    public void A_custom_folder_holds_the_database_directly()
    {
        var folder = Path.Combine(Path.GetTempPath(), "eic-data");

        Assert.Equal(Path.Combine(folder, "cockpit.sqlite"), DatabasePath.Resolve(folder));
    }

    [Theory]
    [InlineData("relative/folder")]
    [InlineData(@"\\server\share")]
    public void A_relative_or_network_folder_is_refused(string folder)
    {
        Assert.Throws<ArgumentException>(() => DatabasePath.Resolve(folder));
    }
}
