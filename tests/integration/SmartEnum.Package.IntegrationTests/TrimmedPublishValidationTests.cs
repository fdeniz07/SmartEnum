namespace SmartEnum.Package.IntegrationTests;

[Collection(nameof(PackageConsumerCollection))]
public sealed class TrimmedPublishValidationTests
{
    private readonly PackageConsumerFixture _fixture;

    public TrimmedPublishValidationTests(PackageConsumerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void Trimmed_publish_produces_runnable_executable_and_probe_success()
    {
        PackageConsumerFixture.TrimmedPublishResult result = _fixture.PublishTrimmedAndRunProbe();
        Console.WriteLine($"TRIM_PUBLISH_EXIT={result.PublishCommand.ExitCode}");
        Console.WriteLine($"TRIM_RUNTIME_EXIT={result.RuntimeCommand.ExitCode}");
        Console.WriteLine($"TRIM_EXECUTABLE={result.PublishedExecutablePath}");
        Console.WriteLine($"TRIM_RUNTIME_STDOUT={result.RuntimeCommand.Stdout.Trim()}");
        Console.WriteLine($"TRIM_RUNTIME_STDERR={result.RuntimeCommand.Stderr.Trim()}");

        Assert.Equal(0, result.PublishCommand.ExitCode);
        Assert.Equal(0, result.RuntimeCommand.ExitCode);
        Assert.True(File.Exists(result.PublishedExecutablePath), $"Missing published executable: {result.PublishedExecutablePath}");
        Assert.Contains("PROBE_OK", result.RuntimeCommand.Stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("PROBE_FAIL", result.RuntimeCommand.Stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("PROBE_FAIL", result.RuntimeCommand.Stderr, StringComparison.Ordinal);
    }

    [Fact]
    public void Trimmed_publish_uses_expected_command_shape_and_warning_policy()
    {
        PackageConsumerFixture.TrimmedPublishResult result = _fixture.PublishTrimmedAndRunProbe();
        Console.WriteLine($"TRIM_PUBLISH_COMMAND={result.PublishCommand.FileName} {string.Join(' ', result.PublishCommand.Arguments)}");
        Console.WriteLine($"TRIM_WARNING_COUNT={result.Warnings.Count}");
        foreach (PackageConsumerFixture.TrimWarning warning in result.Warnings)
        {
            Console.WriteLine($"TRIM_WARNING={warning.Id}|{warning.Category}|{warning.Decision}|{warning.Message}");
        }

        Assert.Equal("dotnet", result.PublishCommand.FileName);
        Assert.Contains("publish", result.PublishCommand.Arguments, StringComparer.Ordinal);
        Assert.Contains("-r", result.PublishCommand.Arguments, StringComparer.Ordinal);
        Assert.Contains("linux-x64", result.PublishCommand.Arguments, StringComparer.Ordinal);
        Assert.Contains("-p:PublishTrimmed=true", result.PublishCommand.Arguments, StringComparer.Ordinal);
        Assert.Contains("-p:TrimMode=full", result.PublishCommand.Arguments, StringComparer.Ordinal);
        Assert.Contains("--self-contained", result.PublishCommand.Arguments, StringComparer.Ordinal);
        Assert.Contains("true", result.PublishCommand.Arguments, StringComparer.Ordinal);

        Assert.DoesNotContain(
            result.Warnings,
            static warning => warning.Category == PackageConsumerFixture.WarningCategory.Fail);
        Assert.DoesNotContain(
            result.Warnings,
            static warning =>
                warning.Category == PackageConsumerFixture.WarningCategory.Investigate
                && warning.Decision.StartsWith("UNRESOLVED:", StringComparison.Ordinal));
    }
}
