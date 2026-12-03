using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SmartEnum.Package.IntegrationTests;

public sealed class PackageConsumerFixture : IAsyncLifetime
{
    public const string PackageId = "SmartEnum";

    private bool _initialized;
    private readonly List<CommandResult> _executedCommands = [];

    public string WorkspaceRoot { get; private set; } = string.Empty;
    public string PackagingProjectPath { get; private set; } = string.Empty;
    public string PackageVersion { get; private set; } = string.Empty;
    public string FeedDirectory { get; private set; } = string.Empty;
    public string PackagesDirectory { get; private set; } = string.Empty;
    public string ConsumerDirectory { get; private set; } = string.Empty;
    public string ConsumerProjectPath { get; private set; } = string.Empty;
    public string PackagePath { get; private set; } = string.Empty;
    public string BuildStdout { get; private set; } = string.Empty;
    public string BuildStderr { get; private set; } = string.Empty;
    public string GeneratedSource { get; private set; } = string.Empty;
    public string AnalyzerPath { get; private set; } = string.Empty;
    public string AssetsFilePath { get; private set; } = string.Empty;
    public string ConsumerOutputDirectory { get; private set; } = string.Empty;
    public string ProbeStdout { get; private set; } = string.Empty;
    public string ProbeStderr { get; private set; } = string.Empty;
    public int ProbeExitCode { get; private set; }
    public TrimmedPublishResult? LastTrimmedPublishResult { get; private set; }
    public AotPublishResult? LastAotPublishResult { get; private set; }
    public IReadOnlyList<CommandResult> ExecutedCommands => _executedCommands;

    public ValueTask InitializeAsync()
    {
        if (_initialized)
        {
            return ValueTask.CompletedTask;
        }

        string repoRoot = LocateRepositoryRoot();
        WorkspaceRoot = Path.Combine(Path.GetTempPath(), "smartenum-r3-" + Guid.NewGuid().ToString("N"));
        PackagingProjectPath = Path.Combine(repoRoot, "src", "SmartEnum.Packaging", "SmartEnum.Packaging.csproj");
        PackageVersion = ResolveCanonicalPackageVersion(PackagingProjectPath);
        FeedDirectory = Path.Combine(WorkspaceRoot, "feed");
        PackagesDirectory = Path.Combine(WorkspaceRoot, "packages");
        ConsumerDirectory = Path.Combine(WorkspaceRoot, "consumer");
        ConsumerProjectPath = Path.Combine(ConsumerDirectory, "Consumer.csproj");
        AssetsFilePath = Path.Combine(ConsumerDirectory, "obj", "project.assets.json");

        Directory.CreateDirectory(FeedDirectory);
        Directory.CreateDirectory(PackagesDirectory);
        Directory.CreateDirectory(ConsumerDirectory);

        File.Copy(
            Path.Combine(repoRoot, "global.json"),
            Path.Combine(WorkspaceRoot, "global.json"),
            overwrite: true);

        WriteNuGetConfig();
        WriteConsumerProject();
        PackShippingPackage(repoRoot);
        RestoreAndBuildConsumer();
        CaptureAnalyzerPath();
        CaptureGeneratedSource();
        RunProbe();

        _initialized = true;
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        try
        {
            if (!string.IsNullOrEmpty(WorkspaceRoot) && Directory.Exists(WorkspaceRoot))
            {
                Directory.Delete(WorkspaceRoot, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup of the disposable temp workspace.
        }

        return ValueTask.CompletedTask;
    }

    private void WriteNuGetConfig()
    {
        string configPath = Path.Combine(WorkspaceRoot, "nuget.config");
        File.WriteAllText(
            configPath,
            """
            <?xml version="1.0" encoding="utf-8"?>
            <configuration>
              <packageSources>
                <clear />
                <add key="smartenum-local" value="./feed" />
                <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
              </packageSources>
              <packageSourceMapping>
                <packageSource key="smartenum-local">
                  <package pattern="SmartEnum" />
                </packageSource>
                <packageSource key="nuget.org">
                  <package pattern="*" />
                </packageSource>
              </packageSourceMapping>
            </configuration>
            """,
            Encoding.UTF8);
    }

    private void WriteConsumerProject()
    {
        File.WriteAllText(
            ConsumerProjectPath,
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net10.0</TargetFramework>
                <ImplicitUsings>enable</ImplicitUsings>
                <Nullable>enable</Nullable>
                <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
                <CompilerGeneratedFilesOutputPath>obj/generated</CompilerGeneratedFilesOutputPath>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="SmartEnum" Version="$PACKAGE_VERSION$" />
              </ItemGroup>
            </Project>
            """.Replace("$PACKAGE_VERSION$", PackageVersion, StringComparison.Ordinal),
            Encoding.UTF8);

        File.WriteAllText(
            Path.Combine(ConsumerDirectory, "OrderStatus.cs"),
            """
            using SmartEnum;

            namespace Consumer;

            public sealed partial class OrderStatus : SmartEnum<OrderStatus, int>
            {
                public static readonly OrderStatus Pending = new("Pending", 1);
                public static readonly OrderStatus Processing = new("Processing", 2);
                public static readonly OrderStatus Completed = new("Completed", 3);

                private OrderStatus(string name, int value)
                    : base(name, value)
                {
                }
            }
            """,
            Encoding.UTF8);

        File.WriteAllText(
            Path.Combine(ConsumerDirectory, "PaymentStatus.cs"),
            """
            using SmartEnum;

            namespace Consumer;

            public sealed partial class PaymentStatus : SmartEnum<PaymentStatus, int>
            {
                public static readonly PaymentStatus Pending = new("Pending", 10);
                public static readonly PaymentStatus Paid = new("Paid", 20);

                private PaymentStatus(string name, int value)
                    : base(name, value)
                {
                }
            }
            """,
            Encoding.UTF8);

        File.WriteAllText(
            Path.Combine(ConsumerDirectory, "Program.cs"),
            """
            using Consumer;

            int failures = 0;

            void Fail(string message)
            {
                failures++;
                Console.Error.WriteLine("PROBE_FAIL: " + message);
            }

            try
            {
                if (!ReferenceEquals(OrderStatus.Registry, OrderStatus.Registry))
                {
                    Fail("Registry should return the same singleton instance on repeated access");
                }

                if (OrderStatus.List.Count != 3)
                {
                    Fail($"List.Count expected 3, actual {OrderStatus.List.Count}");
                }

                if (!ReferenceEquals(OrderStatus.List[0], OrderStatus.Pending)
                    || !ReferenceEquals(OrderStatus.List[1], OrderStatus.Processing)
                    || !ReferenceEquals(OrderStatus.List[2], OrderStatus.Completed))
                {
                    Fail("List order does not match Pending, Processing, Completed");
                }

                if (!ReferenceEquals(OrderStatus.FromName("Pending"), OrderStatus.Pending))
                {
                    Fail("FromName(Pending) mismatch");
                }

                if (!ReferenceEquals(OrderStatus.FromValue(2), OrderStatus.Processing))
                {
                    Fail("FromValue(2) mismatch");
                }

                bool fromNameMissingThrows = false;
                try
                {
                    _ = OrderStatus.FromName("Missing");
                }
                catch (KeyNotFoundException)
                {
                    fromNameMissingThrows = true;
                }

                if (!fromNameMissingThrows)
                {
                    Fail("FromName(Missing) should throw KeyNotFoundException");
                }

                bool fromValueMissingThrows = false;
                try
                {
                    _ = OrderStatus.FromValue(99);
                }
                catch (KeyNotFoundException)
                {
                    fromValueMissingThrows = true;
                }

                if (!fromValueMissingThrows)
                {
                    Fail("FromValue(99) should throw KeyNotFoundException");
                }

                if (!OrderStatus.TryFromName("Completed", out OrderStatus? byName)
                    || !ReferenceEquals(byName, OrderStatus.Completed))
                {
                    Fail("TryFromName(Completed) mismatch");
                }

                if (OrderStatus.TryFromName("Missing", out OrderStatus? missingName) || missingName is not null)
                {
                    Fail("TryFromName(Missing) should miss");
                }

                if (!OrderStatus.TryFromValue(3, out OrderStatus? byValue)
                    || !ReferenceEquals(byValue, OrderStatus.Completed))
                {
                    Fail("TryFromValue(3) mismatch");
                }

                if (OrderStatus.TryFromValue(99, out OrderStatus? missingValue) || missingValue is not null)
                {
                    Fail("TryFromValue(99) should miss");
                }

                if (!OrderStatus.ContainsName("Processing") || OrderStatus.ContainsName("Missing"))
                {
                    Fail("ContainsName hit/miss mismatch");
                }

                if (!OrderStatus.ContainsValue(1) || OrderStatus.ContainsValue(99))
                {
                    Fail("ContainsValue hit/miss mismatch");
                }

                if (!(OrderStatus.Pending == OrderStatus.FromValue(1)))
                {
                    Fail("Equality operator should treat same-value instances as equal");
                }

                OrderStatus? nullStatus = null;
                if (OrderStatus.Pending == nullStatus || nullStatus == OrderStatus.Pending)
                {
                    Fail("Null comparisons should be false for non-null instance");
                }

                if (!(nullStatus == null))
                {
                    Fail("Null equality should be true when both operands are null");
                }

                if (OrderStatus.Pending.Equals(PaymentStatus.Pending))
                {
                    Fail("Instances across different SmartEnum domains should not be equal");
                }

                if (PaymentStatus.List.Count != 2
                    || !ReferenceEquals(PaymentStatus.List[0], PaymentStatus.Pending)
                    || !ReferenceEquals(PaymentStatus.List[1], PaymentStatus.Paid))
                {
                    Fail("PaymentStatus.List order/count mismatch");
                }

                if (!ReferenceEquals(PaymentStatus.FromName("Paid"), PaymentStatus.Paid)
                    || !ReferenceEquals(PaymentStatus.FromValue(20), PaymentStatus.Paid))
                {
                    Fail("PaymentStatus lookup mismatch");
                }

                if (failures == 0)
                {
                    Console.WriteLine("PROBE_OK");
                }
            }
            catch (Exception exception)
            {
                Fail(exception.ToString());
            }

            return failures == 0 ? 0 : 1;
            """,
            Encoding.UTF8);
    }

    private void PackShippingPackage(string repoRoot)
    {
        CommandResult pack = RunDotNet(
            workingDirectory: repoRoot,
            arguments: ["pack", PackagingProjectPath, "-c", "Release", "--nologo", "-o", FeedDirectory],
            nugetPackagesDirectory: null);
        _executedCommands.Add(pack);

        if (pack.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "Packaging failed."
                + Environment.NewLine
                + FormatCommandFailure("dotnet pack", pack));
        }

        PackagePath = Path.Combine(FeedDirectory, $"{PackageId}.{PackageVersion}.nupkg");
        if (!File.Exists(PackagePath))
        {
            string listing = string.Join(
                Environment.NewLine,
                Directory.Exists(FeedDirectory)
                    ? Directory.GetFiles(FeedDirectory).Select(Path.GetFileName)
                    : ["<feed missing>"]);
            throw new InvalidOperationException(
                $"Expected package '{PackageId}.{PackageVersion}.nupkg' was not produced."
                + Environment.NewLine
                + "Feed contents:"
                + Environment.NewLine
                + listing
                + Environment.NewLine
                + FormatCommandFailure("dotnet pack", pack));
        }
    }

    private void RestoreAndBuildConsumer()
    {
        CommandResult restore = RunDotNet(
            workingDirectory: ConsumerDirectory,
            arguments: ["restore", ConsumerProjectPath, "--nologo", "--configfile", Path.Combine(WorkspaceRoot, "nuget.config")],
            nugetPackagesDirectory: PackagesDirectory);
        _executedCommands.Add(restore);
        if (restore.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "Consumer restore failed."
                + Environment.NewLine
                + FormatCommandFailure("dotnet restore", restore));
        }

        CommandResult build = RunDotNet(
            workingDirectory: ConsumerDirectory,
            arguments:
            [
                "build",
                ConsumerProjectPath,
                "-c",
                "Release",
                "--nologo",
                "--no-restore",
                "-p:EmitCompilerGeneratedFiles=true",
            ],
            nugetPackagesDirectory: PackagesDirectory);
        _executedCommands.Add(build);
        BuildStdout = build.Stdout;
        BuildStderr = build.Stderr;
        if (build.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "Consumer build failed."
                + Environment.NewLine
                + FormatCommandFailure("dotnet build", build));
        }

        if (BuildStdout.Contains("CS0311", StringComparison.Ordinal)
            || BuildStderr.Contains("CS0311", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Consumer build reported CS0311."
                + Environment.NewLine
                + FormatCommandFailure("dotnet build", build));
        }

        ConsumerOutputDirectory = Path.Combine(ConsumerDirectory, "bin", "Release", "net10.0");
        if (!Directory.Exists(ConsumerOutputDirectory))
        {
            throw new InvalidOperationException($"Consumer output directory was not created: {ConsumerOutputDirectory}");
        }
    }

    private void CaptureAnalyzerPath()
    {
        CommandResult result = RunDotNet(
            workingDirectory: ConsumerDirectory,
            arguments:
            [
                "msbuild",
                ConsumerProjectPath,
                "-t:ResolveLockFileAnalyzers",
                "-getItem:Analyzer",
                "-nologo",
            ],
            nugetPackagesDirectory: PackagesDirectory);
        _executedCommands.Add(result);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "Failed to read Analyzer items."
                + Environment.NewLine
                + FormatCommandFailure("dotnet msbuild -getItem:Analyzer", result));
        }

        using JsonDocument document = JsonDocument.Parse(result.Stdout);
        if (!document.RootElement.TryGetProperty("Items", out JsonElement items)
            || !items.TryGetProperty("Analyzer", out JsonElement analyzers)
            || analyzers.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException(
                "Analyzer item JSON was missing."
                + Environment.NewLine
                + result.Stdout);
        }

        string? analyzer = analyzers.EnumerateArray()
            .Select(static element => element.TryGetProperty("Identity", out JsonElement identity)
                ? identity.GetString()
                : null)
            .FirstOrDefault(static path =>
                path is not null
                && path.EndsWith("SmartEnum.Generators.dll", StringComparison.OrdinalIgnoreCase));

        if (analyzer is null)
        {
            throw new InvalidOperationException(
                "SmartEnum.Generators.dll analyzer was not found in MSBuild Analyzer items."
                + Environment.NewLine
                + result.Stdout);
        }

        AnalyzerPath = Path.GetFullPath(analyzer);
    }

    private void CaptureGeneratedSource()
    {
        string generatedRoot = Path.Combine(ConsumerDirectory, "obj", "generated");
        if (!Directory.Exists(generatedRoot))
        {
            string objRoot = Path.Combine(ConsumerDirectory, "obj");
            string listing = Directory.Exists(objRoot)
                ? string.Join(
                    Environment.NewLine,
                    Directory.GetFiles(objRoot, "*.cs", SearchOption.AllDirectories)
                        .Select(path => Path.GetRelativePath(objRoot, path)))
                : "<obj missing>";
            throw new InvalidOperationException(
                $"Generated source directory was not created: {generatedRoot}"
                + Environment.NewLine
                + "obj *.cs files:"
                + Environment.NewLine
                + listing);
        }

        string[] files = Directory.GetFiles(generatedRoot, "*.cs", SearchOption.AllDirectories);
        if (files.Length == 0)
        {
            throw new InvalidOperationException($"No generated .cs files were found under {generatedRoot}");
        }

        GeneratedSource = string.Join(
            Environment.NewLine + Environment.NewLine,
            files.Select(File.ReadAllText));
    }

    private void RunProbe()
    {
        CommandResult probe = RunDotNet(
            workingDirectory: ConsumerDirectory,
            arguments: ["run", "--project", ConsumerProjectPath, "-c", "Release", "--no-build", "--nologo"],
            nugetPackagesDirectory: PackagesDirectory);
        _executedCommands.Add(probe);
        ProbeExitCode = probe.ExitCode;
        ProbeStdout = probe.Stdout;
        ProbeStderr = probe.Stderr;
    }

    public TrimmedPublishResult PublishTrimmedAndRunProbe()
    {
        if (LastTrimmedPublishResult is not null)
        {
            return LastTrimmedPublishResult;
        }

        string publishDirectory = Path.Combine(WorkspaceRoot, "publish-trimmed-linux-x64");
        if (Directory.Exists(publishDirectory))
        {
            Directory.Delete(publishDirectory, recursive: true);
        }

        CommandResult restore = RunDotNet(
            workingDirectory: ConsumerDirectory,
            arguments:
            [
                "restore",
                ConsumerProjectPath,
                "--nologo",
                "--configfile",
                Path.Combine(WorkspaceRoot, "nuget.config"),
                "-r",
                "linux-x64",
            ],
            nugetPackagesDirectory: PackagesDirectory);
        _executedCommands.Add(restore);
        if (restore.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "Trimmed publish restore failed."
                + Environment.NewLine
                + FormatCommandFailure("dotnet restore (trimmed)", restore));
        }

        string[] publishArguments =
        [
            "publish",
            ConsumerProjectPath,
            "-c",
            "Release",
            "-r",
            "linux-x64",
            "--self-contained",
            "true",
            "--nologo",
            "--no-restore",
            "-p:PublishTrimmed=true",
            "-p:TrimMode=full",
            "-p:EmitCompilerGeneratedFiles=true",
            "-o",
            publishDirectory,
        ];
        CommandResult publish = RunDotNet(
            workingDirectory: ConsumerDirectory,
            arguments: publishArguments,
            nugetPackagesDirectory: PackagesDirectory);
        _executedCommands.Add(publish);
        if (publish.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "Trimmed publish failed."
                + Environment.NewLine
                + FormatCommandFailure("dotnet publish", publish));
        }

        List<TrimWarning> warnings = CollectPublishWarnings(publish, "dotnet publish (trimmed)");
        ValidatePublishWarningPolicy(warnings, "Trim");

        string executablePath = ResolvePublishedExecutablePath(publishDirectory, "Trimmed");
        CommandResult runtime = RunPublishedExecutable(executablePath);
        _executedCommands.Add(runtime);
        AssertSuccessfulProbe(runtime, "Trimmed");

        LastTrimmedPublishResult = new TrimmedPublishResult(
            publish,
            runtime,
            executablePath,
            warnings);
        return LastTrimmedPublishResult;
    }

    public AotPublishResult PublishAotAndRunProbe()
    {
        if (LastAotPublishResult is not null)
        {
            return LastAotPublishResult;
        }

        ToolchainInfo toolchain = CaptureToolchainInfo();
        EnsureNativeAotToolchain(toolchain);

        string publishDirectory = Path.Combine(WorkspaceRoot, "publish-aot-linux-x64");
        if (Directory.Exists(publishDirectory))
        {
            Directory.Delete(publishDirectory, recursive: true);
        }

        CommandResult restore = RunLinuxCapableDotNet(
            arguments:
            [
                "restore",
                ConsumerProjectPath,
                "--nologo",
                "--configfile",
                Path.Combine(WorkspaceRoot, "nuget.config"),
                "-r",
                "linux-x64",
                "-p:PublishAot=true",
            ],
            nugetPackagesDirectory: PackagesDirectory);
        _executedCommands.Add(restore);
        if (restore.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "Native AOT restore failed."
                + Environment.NewLine
                + FormatCommandFailure("dotnet restore (native aot)", restore));
        }

        string[] publishArguments =
        [
            "publish",
            ConsumerProjectPath,
            "-c",
            "Release",
            "-r",
            "linux-x64",
            "--self-contained",
            "true",
            "--nologo",
            "-p:PublishAot=true",
            "-p:EmitCompilerGeneratedFiles=true",
            "-o",
            publishDirectory,
        ];
        CommandResult publish = RunLinuxCapableDotNet(
            arguments: publishArguments,
            nugetPackagesDirectory: PackagesDirectory);
        _executedCommands.Add(publish);
        if (publish.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "Native AOT publish failed."
                + Environment.NewLine
                + toolchain
                + Environment.NewLine
                + FormatCommandFailure("dotnet publish (native aot)", publish));
        }

        List<TrimWarning> warnings = CollectPublishWarnings(publish, "dotnet publish (native aot)");
        ValidatePublishWarningPolicy(warnings, "Native AOT");

        string executablePath;
        try
        {
            executablePath = ResolvePublishedExecutablePath(publishDirectory, "Native AOT");
        }
        catch (InvalidOperationException exception)
        {
            throw new InvalidOperationException(
                "Native AOT publish did not produce a native executable."
                + Environment.NewLine
                + toolchain
                + Environment.NewLine
                + exception.Message
                + Environment.NewLine
                + FormatCommandFailure("dotnet publish (native aot)", publish),
                exception);
        }

        if (File.Exists(Path.Combine(publishDirectory, "libcoreclr.so")))
        {
            throw new InvalidOperationException(
                "Native AOT publish produced a framework-dependent/self-contained CoreCLR layout (libcoreclr.so), not a native binary."
                + Environment.NewLine
                + toolchain
                + Environment.NewLine
                + FormatCommandFailure("dotnet publish (native aot)", publish));
        }

        AssertNativeLinuxExecutable(executablePath);

        CommandResult runtime = RunPublishedExecutable(executablePath);
        _executedCommands.Add(runtime);
        AssertSuccessfulProbe(runtime, "Native AOT");

        LastAotPublishResult = new AotPublishResult(
            publish,
            runtime,
            executablePath,
            warnings,
            toolchain);
        return LastAotPublishResult;
    }

    private static void ValidatePublishWarningPolicy(IReadOnlyList<TrimWarning> warnings, string scenario)
    {
        TrimWarning[] categoryA = [.. warnings.Where(static warning => warning.Category == WarningCategory.Fail)];
        if (categoryA.Length > 0)
        {
            throw new InvalidOperationException(
                $"{scenario} warning policy failed: Category A warnings detected."
                + Environment.NewLine
                + string.Join(Environment.NewLine, categoryA.Select(static warning => warning.ToString())));
        }

        TrimWarning[] unresolved = [.. warnings.Where(static warning =>
            warning.Category == WarningCategory.Investigate
            && warning.Decision.StartsWith("UNRESOLVED:", StringComparison.Ordinal))];
        if (unresolved.Length > 0)
        {
            throw new InvalidOperationException(
                $"{scenario} warning policy failed: Category B warnings require explicit disposition."
                + Environment.NewLine
                + string.Join(Environment.NewLine, unresolved.Select(static warning => warning.ToString())));
        }
    }

    private static List<TrimWarning> CollectPublishWarnings(CommandResult publish, string origin)
    {
        var warnings = new List<TrimWarning>();
        string combinedOutput = publish.Stdout + Environment.NewLine + publish.Stderr;
        string[] lines = combinedOutput.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        foreach (string line in lines)
        {
            if (!line.Contains("warning", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Match idMatch = Regex.Match(line, @"\b([A-Z]{2,}\d{4,})\b", RegexOptions.CultureInvariant);
            string id = idMatch.Success ? idMatch.Groups[1].Value : "UNKNOWN";
            WarningCategory category = ClassifyWarning(id);
            string decision = category switch
            {
                WarningCategory.Fail => "FAIL: Trimming/AOT compatibility risk. Requires code/config remediation before acceptance.",
                WarningCategory.Investigate => "UNRESOLVED: Requires explicit maintainer disposition before acceptance.",
                WarningCategory.Allow => "ALLOW: Accepted with documented technical justification.",
                _ => throw new InvalidOperationException("Unexpected warning category."),
            };
            warnings.Add(new TrimWarning(
                id,
                line.Trim(),
                origin,
                category,
                decision));
        }

        return warnings;
    }

    private static WarningCategory ClassifyWarning(string warningId)
    {
        if (warningId.StartsWith("IL", StringComparison.Ordinal))
        {
            return WarningCategory.Fail;
        }

        return warningId == "UNKNOWN"
            ? WarningCategory.Investigate
            : WarningCategory.Investigate;
    }

    private static void AssertSuccessfulProbe(CommandResult runtime, string scenario)
    {
        if (runtime.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"{scenario} runtime execution failed."
                + Environment.NewLine
                + FormatCommandFailure("published executable", runtime));
        }

        if (!runtime.Stdout.Contains("PROBE_OK", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"{scenario} runtime probe did not report PROBE_OK."
                + Environment.NewLine
                + FormatCommandFailure("published executable", runtime));
        }

        if (runtime.Stdout.Contains("PROBE_FAIL", StringComparison.Ordinal)
            || runtime.Stderr.Contains("PROBE_FAIL", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"{scenario} runtime probe reported PROBE_FAIL."
                + Environment.NewLine
                + FormatCommandFailure("published executable", runtime));
        }
    }

    private static void AssertNativeLinuxExecutable(string executablePath)
    {
        using FileStream stream = File.OpenRead(executablePath);
        Span<byte> header = stackalloc byte[4];
        int read = stream.Read(header);
        bool isElf = read == 4
            && header[0] == 0x7F
            && header[1] == (byte)'E'
            && header[2] == (byte)'L'
            && header[3] == (byte)'F';
        if (!isElf)
        {
            string hex = read <= 0
                ? "<empty>"
                : Convert.ToHexString(header[..read]);
            throw new InvalidOperationException(
                "Native executable format verification failed: expected ELF linux-x64 binary."
                + Environment.NewLine
                + $"Path: {executablePath}"
                + Environment.NewLine
                + $"Header: {hex}");
        }
    }

    private ToolchainInfo CaptureToolchainInfo()
    {
        if (OperatingSystem.IsWindows())
        {
            EnsureLinuxDotNetSdk();
            CommandResult probe = RunWslScript(
                """
                set -euo pipefail
                export DOTNET_ROOT="$HOME/.dotnet"
                export PATH="$DOTNET_ROOT:$PATH"
                echo "SDK=$("$DOTNET_ROOT/dotnet" --version)"
                if command -v clang >/dev/null 2>&1; then
                  echo "CLANG=$(clang --version | head -n 1)"
                else
                  echo "CLANG=clang missing"
                fi
                if [ -f /usr/include/zlib.h ]; then
                  echo "ZLIB=present"
                else
                  echo "ZLIB=missing"
                fi
                """);
            _executedCommands.Add(probe);
            if (probe.ExitCode != 0)
            {
                return new ToolchainInfo(
                    "unavailable",
                    "clang missing",
                    "linux-x64",
                    "zlib unknown",
                    probe.Stdout + probe.Stderr);
            }

            string sdk = ReadProbeValue(probe.Stdout, "SDK=") ?? "unavailable";
            string clang = ReadProbeValue(probe.Stdout, "CLANG=") ?? "clang missing";
            string zlib = ReadProbeValue(probe.Stdout, "ZLIB=") ?? "unknown";
            return new ToolchainInfo(sdk, clang, "linux-x64", zlib, probe.Stdout.Trim());
        }

        CommandResult sdkResult = RunProcess(
            fileName: "dotnet",
            workingDirectory: ConsumerDirectory,
            arguments: ["--version"],
            additionalEnvironment: null);
        _executedCommands.Add(sdkResult);
        CommandResult clangResult = RunProcess(
            fileName: "clang",
            workingDirectory: ConsumerDirectory,
            arguments: ["--version"],
            additionalEnvironment: null);
        _executedCommands.Add(clangResult);

        string sdkVersion = sdkResult.ExitCode == 0 ? sdkResult.Stdout.Trim() : "unavailable";
        string clangVersion = clangResult.ExitCode == 0
            ? clangResult.Stdout.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? clangResult.Stdout.Trim()
            : "clang missing";
        bool zlibPresent = File.Exists("/usr/include/zlib.h");
        return new ToolchainInfo(sdkVersion, clangVersion, "linux-x64", zlibPresent ? "present" : "missing", string.Empty);
    }

    private static string? ReadProbeValue(string stdout, string prefix)
    {
        string[] lines = stdout.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        string? line = Array.Find(lines, candidate => candidate.StartsWith(prefix, StringComparison.Ordinal));
        return line is null ? null : line[prefix.Length..].Trim();
    }

    private void EnsureNativeAotToolchain(ToolchainInfo toolchain)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(toolchain.SdkVersion)
            || toolchain.SdkVersion.StartsWith("unavailable", StringComparison.Ordinal))
        {
            missing.Add("Linux .NET SDK 10.0.404");
        }

        if (toolchain.ClangVersion == "clang missing")
        {
            missing.Add("clang");
        }

        if (toolchain.ZlibStatus == "missing")
        {
            missing.Add("zlib1g-dev");
        }

        if (missing.Count == 0)
        {
            return;
        }

        throw new ToolchainPrerequisiteException(
            "Native AOT toolchain prerequisite failed for linux-x64."
            + Environment.NewLine
            + "Missing: " + string.Join(", ", missing)
            + Environment.NewLine
            + "Install on Ubuntu: sudo apt-get install -y clang zlib1g-dev"
            + Environment.NewLine
            + "Linux SDK: user-local install of 10.0.404 via https://dot.net/v1/dotnet-install.sh"
            + Environment.NewLine
            + toolchain
            + (string.IsNullOrWhiteSpace(toolchain.RawProbe) ? string.Empty : Environment.NewLine + toolchain.RawProbe));
    }

    private void EnsureLinuxDotNetSdk()
    {
        CommandResult install = RunWslScript(
            """
            set -euo pipefail
            export DOTNET_ROOT="$HOME/.dotnet"
            mkdir -p "$DOTNET_ROOT"
            current="$("$DOTNET_ROOT/dotnet" --version 2>/dev/null || true)"
            if [ "$current" = "10.0.404" ]; then
              echo "SDK already $current"
              exit 0
            fi
            curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install-smartenum.sh
            bash /tmp/dotnet-install-smartenum.sh --version 10.0.404 --install-dir "$DOTNET_ROOT"
            "$DOTNET_ROOT/dotnet" --version
            """);
        _executedCommands.Add(install);
        if (install.ExitCode != 0)
        {
            throw new ToolchainPrerequisiteException(
                "Native AOT toolchain prerequisite failed: could not install Linux .NET SDK 10.0.404 into $HOME/.dotnet."
                + Environment.NewLine
                + FormatCommandFailure("wsl dotnet-install", install));
        }
    }

    private CommandResult RunLinuxCapableDotNet(IReadOnlyList<string> arguments, string? nugetPackagesDirectory)
    {
        if (!OperatingSystem.IsWindows())
        {
            return RunDotNet(ConsumerDirectory, arguments, nugetPackagesDirectory);
        }

        string wslConsumer = ConvertWindowsPathToWsl(ConsumerDirectory);
        string wslPackages = nugetPackagesDirectory is null
            ? string.Empty
            : ConvertWindowsPathToWsl(nugetPackagesDirectory);
        var quotedArgs = arguments.Select(argument =>
        {
            string linuxArgument = IsWindowsPath(argument) ? ConvertWindowsPathToWsl(argument) : argument;
            return "'" + linuxArgument.Replace("'", "'\\''") + "'";
        });
        string joinedArgs = string.Join(" ", quotedArgs);
        string nugetExport = string.IsNullOrEmpty(wslPackages)
            ? "unset NUGET_PACKAGES"
            : "export NUGET_PACKAGES='" + wslPackages.Replace("'", "'\\''") + "'";
        return RunWslScript(
            $"""
            set -euo pipefail
            export DOTNET_ROOT="$HOME/.dotnet"
            export PATH="$DOTNET_ROOT:$PATH"
            {nugetExport}
            cd '{wslConsumer.Replace("'", "'\\''")}'
            "$DOTNET_ROOT/dotnet" {joinedArgs}
            """);
    }

    private CommandResult RunWslScript(string script)
    {
        Directory.CreateDirectory(WorkspaceRoot);
        string scriptPath = Path.Combine(WorkspaceRoot, "wsl-native-aot.sh");
        File.WriteAllText(scriptPath, script.Replace("\r\n", "\n", StringComparison.Ordinal) + "\n");
        string wslScript = ConvertWindowsPathToWsl(scriptPath);
        return RunProcess(
            fileName: "wsl",
            workingDirectory: ConsumerDirectory,
            arguments: ["--exec", "bash", wslScript],
            additionalEnvironment: null);
    }

    private string ResolvePublishedExecutablePath(string publishDirectory, string scenario)
    {
        if (!Directory.Exists(publishDirectory))
        {
            throw new InvalidOperationException($"{scenario} publish output directory was not created: {publishDirectory}");
        }

        string executableName = Path.GetFileNameWithoutExtension(ConsumerProjectPath);
        string executablePath = Path.Combine(publishDirectory, executableName);
        if (File.Exists(executablePath))
        {
            return executablePath;
        }

        string[] files = Directory.GetFiles(publishDirectory);
        string listing = files.Length == 0
            ? "<empty>"
            : string.Join(Environment.NewLine, files.Select(Path.GetFileName));
        throw new InvalidOperationException(
            $"Published executable was not found at expected path: {executablePath}"
            + Environment.NewLine
            + "Publish directory contents:"
            + Environment.NewLine
            + listing);
    }

    private CommandResult RunPublishedExecutable(string executablePath)
    {
        if (OperatingSystem.IsWindows())
        {
            // The trimmed publish target is linux-x64. On Windows hosts we execute it through WSL.
            string linuxPath = ConvertWindowsPathToWsl(executablePath);
            return RunProcess(
                fileName: "wsl",
                workingDirectory: ConsumerDirectory,
                arguments: ["--exec", linuxPath],
                additionalEnvironment: null);
        }

        return RunProcess(
            fileName: executablePath,
            workingDirectory: ConsumerDirectory,
            arguments: [],
            additionalEnvironment: null);
    }

    private static bool IsWindowsPath(string value)
        => value.Length >= 3
            && char.IsLetter(value[0])
            && value[1] == ':'
            && (value[2] == '\\' || value[2] == '/');

    private static string ConvertWindowsPathToWsl(string windowsPath)
    {
        string fullPath = Path.GetFullPath(windowsPath);
        string root = Path.GetPathRoot(fullPath) ?? throw new InvalidOperationException($"Could not resolve root for path: {windowsPath}");
        if (root.Length < 2 || root[1] != ':')
        {
            throw new InvalidOperationException($"Unexpected Windows path format: {windowsPath}");
        }

        char driveLetter = char.ToLowerInvariant(root[0]);
        string tail = fullPath[root.Length..].Replace('\\', '/');
        return $"/mnt/{driveLetter}/{tail}";
    }

    private static string LocateRepositoryRoot()
    {
        string? directory = AppContext.BaseDirectory;
        while (!string.IsNullOrEmpty(directory))
        {
            string candidate = Path.Combine(directory, "SmartEnum.slnx");
            string packaging = Path.Combine(directory, "src", "SmartEnum.Packaging", "SmartEnum.Packaging.csproj");
            if (File.Exists(candidate) && File.Exists(packaging))
            {
                return directory;
            }

            directory = Directory.GetParent(directory)?.FullName;
        }

        throw new InvalidOperationException(
            "Could not locate repository root by walking up from the test base directory.");
    }

    private static CommandResult RunDotNet(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        string? nugetPackagesDirectory)
    {
        Dictionary<string, string?>? environment = nugetPackagesDirectory is null
            ? null
            : new Dictionary<string, string?>
            {
                ["NUGET_PACKAGES"] = nugetPackagesDirectory,
            };
        return RunProcess(
            fileName: "dotnet",
            workingDirectory: workingDirectory,
            arguments: arguments,
            additionalEnvironment: environment);
    }

    private static CommandResult RunProcess(
        string fileName,
        string workingDirectory,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string?>? additionalEnvironment)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (additionalEnvironment is not null)
        {
            foreach (KeyValuePair<string, string?> entry in additionalEnvironment)
            {
                if (entry.Value is null)
                {
                    startInfo.Environment.Remove(entry.Key);
                }
                else
                {
                    startInfo.Environment[entry.Key] = entry.Value;
                }
            }
        }

        using var process = new Process { StartInfo = startInfo };
        string[] argumentsSnapshot = [.. arguments];
        var stopwatch = Stopwatch.StartNew();
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        process.OutputDataReceived += (_, args) =>
        {
            if (args.Data is not null)
            {
                stdout.AppendLine(args.Data);
            }
        };
        process.ErrorDataReceived += (_, args) =>
        {
            if (args.Data is not null)
            {
                stderr.AppendLine(args.Data);
            }
        };

        if (!process.Start())
        {
            throw new InvalidOperationException("Failed to start dotnet process.");
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
        stopwatch.Stop();

        return new CommandResult(
            workingDirectory,
            fileName,
            argumentsSnapshot,
            process.ExitCode,
            stdout.ToString(),
            stderr.ToString(),
            stopwatch.Elapsed);
    }

    private static string FormatCommandFailure(string step, CommandResult result)
        => $"{step} exited with code {result.ExitCode}."
            + Environment.NewLine
            + $"WorkingDirectory: {result.WorkingDirectory}"
            + Environment.NewLine
            + $"Command: {result.FileName} {string.Join(' ', result.Arguments)}"
            + Environment.NewLine
            + $"Duration: {result.Duration}"
            + Environment.NewLine
            + "STDOUT:"
            + Environment.NewLine
            + result.Stdout
            + Environment.NewLine
            + "STDERR:"
            + Environment.NewLine
            + result.Stderr;

    private static string ResolveCanonicalPackageVersion(string packagingProjectPath)
    {
        // Prefer the shared shipping version props (imported by Packaging + SystemTextJson).
        string? propsPath = ResolveShippingPackageVersionPropsPath(packagingProjectPath);
        string text;
        string sourcePath;
        if (propsPath is not null)
        {
            text = File.ReadAllText(propsPath);
            sourcePath = propsPath;
        }
        else
        {
            text = File.ReadAllText(packagingProjectPath);
            sourcePath = packagingProjectPath;
        }

        Match match = Regex.Match(
            text,
            "<Version>\\s*([^<]+?)\\s*</Version>",
            RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            throw new InvalidOperationException($"Could not resolve <Version> from {sourcePath}.");
        }

        string version = match.Groups[1].Value.Trim();
        if (string.IsNullOrWhiteSpace(version))
        {
            throw new InvalidOperationException($"Packaging version was empty in {sourcePath}.");
        }

        return version;
    }

    private static string? ResolveShippingPackageVersionPropsPath(string packagingProjectPath)
    {
        string? packagingDir = Path.GetDirectoryName(packagingProjectPath);
        if (string.IsNullOrWhiteSpace(packagingDir))
        {
            return null;
        }

        string propsPath = Path.GetFullPath(Path.Combine(packagingDir, "..", "ShippingPackageVersion.props"));
        return File.Exists(propsPath) ? propsPath : null;
    }

    public sealed record CommandResult(
        string WorkingDirectory,
        string FileName,
        IReadOnlyList<string> Arguments,
        int ExitCode,
        string Stdout,
        string Stderr,
        TimeSpan Duration);

    public sealed record TrimWarning(
        string Id,
        string Message,
        string Origin,
        WarningCategory Category,
        string Decision);

    public sealed record TrimmedPublishResult(
        CommandResult PublishCommand,
        CommandResult RuntimeCommand,
        string PublishedExecutablePath,
        IReadOnlyList<TrimWarning> Warnings);

    public sealed record AotPublishResult(
        CommandResult PublishCommand,
        CommandResult RuntimeCommand,
        string PublishedExecutablePath,
        IReadOnlyList<TrimWarning> Warnings,
        ToolchainInfo Toolchain);

    public sealed record ToolchainInfo(
        string SdkVersion,
        string ClangVersion,
        string Rid,
        string ZlibStatus,
        string RawProbe)
    {
        public override string ToString()
            => $"SDK={SdkVersion}; Clang={ClangVersion}; RID={Rid}; zlib={ZlibStatus}";
    }

    public sealed class ToolchainPrerequisiteException : InvalidOperationException
    {
        public ToolchainPrerequisiteException(string message)
            : base(message)
        {
        }
    }

    public enum WarningCategory
    {
        Fail,
        Investigate,
        Allow,
    }
}
