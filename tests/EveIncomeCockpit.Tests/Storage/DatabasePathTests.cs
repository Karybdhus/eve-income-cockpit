using EveIncomeCockpit.Infrastructure.Editions;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class DatabasePathTests
{
    [Fact]
    public void The_database_lives_in_its_own_folder_apart_from_the_installed_app()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.Equal(Path.Combine(localAppData, "EveIncomeCockpitData", "cockpit.sqlite"), DatabasePath.For(AppEdition.Release));
        Assert.NotEqual(Path.GetDirectoryName(DatabasePath.For(AppEdition.Release)), DatabasePath.LegacyFolder());
    }

    [Fact]
    public void The_test_app_shares_neither_data_nor_name_with_the_released_app()
    {
        Assert.NotEqual(DatabasePath.For(AppEdition.Release), DatabasePath.For(AppEdition.Test));
        Assert.NotEqual(AppEdition.Release.Id, AppEdition.Test.Id);
        Assert.NotEqual(AppEdition.Release.Title, AppEdition.Test.Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Test")]
    [InlineData("release")]
    public void Only_an_explicit_release_build_uses_the_real_data(string? name)
    {
        Assert.Same(AppEdition.Test, AppEdition.Named(name));
        Assert.Same(AppEdition.Release, AppEdition.Named("Release"));
    }

    [Theory]
    [InlineData("relative/cockpit.sqlite")]
    [InlineData(@"\\server\share\cockpit.sqlite")]
    public void A_relative_or_network_path_is_refused(string path)
    {
        Assert.Throws<ArgumentException>(() => DatabasePath.Validate(path));
    }
}
