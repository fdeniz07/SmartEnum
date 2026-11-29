namespace SmartEnum.Package.IntegrationTests;

[Collection(nameof(PackageConsumerCollection))]
public sealed class NativeAotPublishValidationTests
{
    private readonly PackageConsumerFixture _fixture;

    public NativeAotPublishValidationTests(PackageConsumerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void Native_aot_publish_produces_runnable_elf_and_probe_success()
    {
        PackageConsumerFixture.AotPublishResult result = _fixture.PublishAotAndRunProbe();
        Console.WriteLine($"AOT_SDK={result.Toolchain.SdkVersion}");
        Console.WriteLine($"AOT_CLANG={result.Toolchain.ClangVersion}");
        Console.WriteLine($"AOT_RID={result.Toolchain.Rid}");
        Console.WriteLine($"AOT_PUBLISH_EXIT={result.PublishCommand.ExitCode}");
        Console.WriteLine($"AOT_RUNTIME_EXIT={result.RuntimeCommand.ExitCode}");
        Console.WriteLine($"AOT_EXECUTABLE={result.PublishedExecutablePath}");
        Console.WriteLine($"AOT_RUNTIME_STDOUT={result.RuntimeCommand.Stdout.Trim()}");
        Console.WriteLine($"AOT_RUNTIME_STDERR={result.RuntimeCommand.Stderr.Trim()}");

        Assert.Equal(0, result.PublishCommand.ExitCode);
        Assert.Equal(0, result.RuntimeCommand.ExitCode);
        Assert.True(File.Exists(result.PublishedExecutablePath), $"Missing native executable: {result.PublishedExecutablePath}");
        AssertElfHeader(result.PublishedExecutablePath);
        Assert.Contains("PROBE_OK", result.RuntimeCommand.Stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("PROBE_FAIL", result.RuntimeCommand.Stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("PROBE_FAIL", result.RuntimeCommand.Stderr, StringComparison.Ordinal);
    }

    [Fact]
    public void Native_aot_publish_uses_expected_command_shape_and_warning_policy()
    {
        PackageConsumerFixture.AotPublishResult result = _fixture.PublishAotAndRunProbe();
        Console.WriteLine($"AOT_PUBLISH_COMMAND={result.PublishCommand.FileName} {string.Join(' ', result.PublishCommand.Arguments)}");
        Console.WriteLine($"AOT_WARNING_COUNT={result.Warnings.Count}");
        foreach (PackageConsumerFixture.TrimWarning warning in result.Warnings)
        {
            Console.WriteLine($"AOT_WARNING={warning.Id}|{warning.Category}|{warning.Decision}|{warning.Message}");
        }

        Assert.Equal("dotnet", result.PublishCommand.FileName);
        Assert.Contains("publish", result.PublishCommand.Arguments, StringComparer.Ordinal);
        Assert.Contains("-r", result.PublishCommand.Arguments, StringComparer.Ordinal);
        Assert.Contains("linux-x64", result.PublishCommand.Arguments, StringComparer.Ordinal);
        Assert.Contains("-p:PublishAot=true", result.PublishCommand.Arguments, StringComparer.Ordinal);
        Assert.DoesNotContain("-p:PublishTrimmed=true", result.PublishCommand.Arguments, StringComparer.Ordinal);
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

    private static void AssertElfHeader(string path)
    {
        byte[] header = new byte[4];
        using FileStream stream = File.OpenRead(path);
        int read = stream.Read(header);
        Assert.Equal(4, read);
        Assert.Equal(0x7F, header[0]);
        Assert.Equal((byte)'E', header[1]);
        Assert.Equal((byte)'L', header[2]);
        Assert.Equal((byte)'F', header[3]);
    }
}
