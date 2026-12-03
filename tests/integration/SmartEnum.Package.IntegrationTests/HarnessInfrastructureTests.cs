using System.Text.RegularExpressions;

namespace SmartEnum.Package.IntegrationTests;

[Collection(nameof(PackageConsumerCollection))]
public sealed class HarnessInfrastructureTests
{
    private readonly PackageConsumerFixture _fixture;

    public HarnessInfrastructureTests(PackageConsumerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void Canonical_package_version_is_resolved_from_packaging_project()
    {
        string packagingDir = Path.GetDirectoryName(_fixture.PackagingProjectPath)
            ?? throw new InvalidOperationException("Packaging project directory could not be resolved.");
        string versionPropsPath = Path.GetFullPath(Path.Combine(packagingDir, "..", "ShippingPackageVersion.props"));
        Assert.True(File.Exists(versionPropsPath), $"Missing shared version props: {versionPropsPath}");

        string versionPropsText = File.ReadAllText(versionPropsPath);
        Match versionMatch = Regex.Match(
            versionPropsText,
            "<Version>\\s*([^<]+?)\\s*</Version>",
            RegexOptions.CultureInvariant);

        Assert.True(versionMatch.Success, $"Could not find <Version> in {versionPropsPath}.");
        Assert.Equal(versionMatch.Groups[1].Value.Trim(), _fixture.PackageVersion);
    }

    [Fact]
    public void Harness_records_executed_commands_with_context_for_diagnostics()
    {
        Assert.NotEmpty(_fixture.ExecutedCommands);
        Assert.Contains(_fixture.ExecutedCommands, static command =>
            command.Arguments.Count > 0
            && command.Arguments[0] == "pack");
        Assert.Contains(_fixture.ExecutedCommands, static command =>
            command.Arguments.Count > 0
            && command.Arguments[0] == "restore");
        Assert.Contains(_fixture.ExecutedCommands, static command =>
            command.Arguments.Count > 0
            && command.Arguments[0] == "build");
        Assert.Contains(_fixture.ExecutedCommands, static command =>
            command.Arguments.Count > 0
            && command.Arguments[0] == "run");

        Assert.All(
            _fixture.ExecutedCommands,
            static command =>
            {
                Assert.False(string.IsNullOrWhiteSpace(command.WorkingDirectory));
                Assert.True(command.Duration >= TimeSpan.Zero);
            });
    }

}
