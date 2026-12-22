using System.Reflection;

namespace EveIncomeCockpit.Infrastructure.Editions;

/// <summary>
/// The released app and the test app are two separate programs: own name, data folder and instance lock, so both can
/// be installed and run side by side. Every build is the test app unless it is explicitly built as a release, so a
/// development or test build never touches the data of the installed app.
/// </summary>
public sealed record AppEdition(string Id, string Title, string DataFolderName)
{
    private const string MetadataKey = "AppEdition";

    public static AppEdition Release { get; } = new("EveIncomeCockpit", "Eve Income Cockpit", "EveIncomeCockpitData");

    public static AppEdition Test { get; } = new("EveIncomeCockpitTest", "Eve Income Cockpit Test", "EveIncomeCockpitTestData");

    /// <summary>The edition this program was built as.</summary>
    public static AppEdition Current { get; } = Named(Metadata(MetadataKey));

    /// <summary>The branch and time a test build was made from; empty when the build did not record them.</summary>
    public static string BuildOrigin { get; } = Origin(Metadata("BuildBranch"), Metadata("BuildTime"));

    /// <summary>Where new test builds appear on the machine that packed this one; empty in every other build.</summary>
    public static string TestBuildFolder { get; } = Metadata("TestBuildFolder") ?? "";

    public bool IsTest => this == Test;

    /// <summary>Anything but an explicit release counts as the test app, so a missing entry never reaches real data.</summary>
    public static AppEdition Named(string? name)
    {
        return name == "Release" ? Release : Test;
    }

    private static string Origin(string? branch, string? time)
    {
        return string.Join(" · ", new[] { branch, time }.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    private static string? Metadata(string key)
    {
        return typeof(AppEdition).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == key)?.Value;
    }
}
