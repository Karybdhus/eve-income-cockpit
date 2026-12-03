using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class DatabasePathTests
{
    [Fact]
    public void The_database_lives_in_its_own_folder_apart_from_the_installed_app()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.Equal(Path.Combine(localAppData, "EveIncomeCockpitData", "cockpit.sqlite"), DatabasePath.Default());
        Assert.NotEqual(Path.GetDirectoryName(DatabasePath.Default()), DatabasePath.LegacyFolder());
    }

    [Theory]
    [InlineData("relative/cockpit.sqlite")]
    [InlineData(@"\\server\share\cockpit.sqlite")]
    public void A_relative_or_network_path_is_refused(string path)
    {
        Assert.Throws<ArgumentException>(() => DatabasePath.Validate(path));
    }
}
