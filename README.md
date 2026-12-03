<p align="center">
  <img src="assets/branding/smartenum-logo.png" alt="SmartEnum Logo" width="180">
</p>

# SmartEnum

English | [Türkçe](README.tr.md)

**Lightweight Smart Enum for .NET**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-14-239120)](https://learn.microsoft.com/dotnet/csharp/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

SmartEnum replaces a traditional .NET `enum` when a closed set of values needs a **name**, a **typed value**, and ordinary C# behavior—lookup, equality, and room for domain methods—without reflection or manual registration.

A consumer declares a `partial` type that inherits `SmartEnum<TEnum, TValue>`. An incremental Roslyn source generator discovers the static instances at compile time. Core validates that set once, then serves lookup and comparison APIs.

## Key features

- Strongly typed named values with a small public API surface
- Compile-time instance discovery (no reflection, no assembly scanning)
- Validated immutable registry and discovery-ordered `List`
- Name/value lookup: `From*`, `TryFrom*`, `Contains*`
- Value-based equality (`==` / `!=` / `Equals`)
- Core assembly with **zero runtime package dependencies**
- Single NuGet package that ships Core + the source generator together
- .NET 10 / C# 14, MIT licensed

## Installation / package status

The shipping package id is **`SmartEnum`**. It is produced by `src/SmartEnum.Packaging` and includes:

| Package content | Location |
| --- | --- |
| Core runtime | `lib/net10.0/SmartEnum.dll` |
| XML documentation | `lib/net10.0/SmartEnum.xml` |
| Source generator | `analyzers/dotnet/cs/SmartEnum.Generators.dll` |
| Generator symbols | `analyzers/dotnet/cs/SmartEnum.Generators.pdb` (inside the main nupkg) |
| Package readme | `README.md` |
| Package icon | `package-icon.png` |

Core portable symbols ship in a companion **`.snupkg`** as `lib/net10.0/SmartEnum.pdb` (not inside the main nupkg). SourceLink uses the .NET 10 SDK built-in repository metadata—no explicit `Microsoft.SourceLink.GitHub` package reference.

There is **no** separately distributed `SmartEnum.Generators` package. One `PackageReference` to `SmartEnum` restores both the runtime types and the analyzer.

> **Publication status:** Preview `1.0.0-preview.1` is published on NuGet.org: [SmartEnum 1.0.0-preview.1](https://www.nuget.org/packages/SmartEnum/1.0.0-preview.1). The GitHub Release is available at [v1.0.0-preview.1](https://github.com/fdeniz07/SmartEnum/releases/tag/v1.0.0-preview.1). This remains a preview release; stable API is **not** claimed. Native AOT / trimming are validated for the documented .NET 10 `linux-x64` Release consumer scenarios ([ROADMAP.md](ROADMAP.md) M2.11, [MANIFEST.md](MANIFEST.md) §6); other RIDs and platforms are not claimed. Operational checklist: [docs/release/nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md).

Intended consumer reference:

```xml
<PackageReference Include="SmartEnum" Version="1.0.0-preview.1" />
```

Consumers do **not** manually implement `ISmartEnumGenerated<T>` and do **not** need a second generator package reference.

Walkthrough with full API notes: [docs/USAGE.md](docs/USAGE.md).

## Quick Start

```csharp
using SmartEnum;

namespace Demo;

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
```

`partial` is required: the source generator emits a second partial declaration that implements `ISmartEnumGenerated<OrderStatus>` and provides the discovered instances. You declare the type, the static fields, and the constructor—not `GetInstances()`.

Practical usage:

```csharp
OrderStatus pending = OrderStatus.FromName("Pending");
OrderStatus processing = OrderStatus.FromValue(2);

bool found = OrderStatus.TryFromName("Completed", out OrderStatus? completed);
bool known = OrderStatus.ContainsName("Pending");

var all = OrderStatus.List; // Pending, Processing, Completed

bool same = OrderStatus.Pending == pending; // true
```

## Lookup examples

```csharp
OrderStatus pending = OrderStatus.FromName("Pending");
OrderStatus alsoPending = OrderStatus.FromValue(1);

bool ok = OrderStatus.TryFromName("Pending", out OrderStatus? match);
bool missing = OrderStatus.TryFromName("Missing", out _);
bool hasName = OrderStatus.ContainsName("Processing");
bool hasValue = OrderStatus.ContainsValue(3);
```

Name comparison is **ordinal** (case-sensitive, no trim). `TryFromName` / `ContainsName` return `false` for null, empty, and whitespace without throwing. `FromName` / `FromValue` throw on invalid or missing input. Details: [docs/USAGE.md](docs/USAGE.md).

## Equality and comparison

Equality is **domain type + `Value`** (`EqualityComparer<TValue>.Default`). `Name`, runtime subtype, and registry membership are not part of equality.

```csharp
bool same = OrderStatus.Pending == OrderStatus.FromValue(1); // true
bool different = OrderStatus.Pending == OrderStatus.Completed; // false
bool notSame = OrderStatus.Pending != OrderStatus.Completed; // true
```

Different domains do not support `==` / `!=` between each other (CS0019). `Equals(object?)` returns `false` across domains.

## How source generation works

1. You declare a top-level `partial` class inheriting `SmartEnum<TEnum, TValue>` with `public static readonly` instances.
2. `SmartEnum.Generators` (shipped under `analyzers/dotnet/cs` in the `SmartEnum` package) discovers those fields at compile time.
3. It emits `ISmartEnumGenerated<TEnum>` and a static array of instances (diagnostics SMARTENUM001–SMARTENUM006).
4. The first operation that actually accesses the registry (`Registry`, `List`, or a lookup that reaches the catalog) validates the set (non-empty, no nulls, unique names and values) and publishes an immutable catalog. Early-return input checks—such as `TryFromName` / `ContainsName` on null, empty, or whitespace, `TryFromValue` / `ContainsValue` on null, and the pre-registry argument checks on `FromName` / `FromValue`—do **not** initialize the registry.

There is **no** reflection-based discovery, **no** runtime assembly scanning, **no** manual registration API, and **no** production `ModuleInitializer` side effect. Design notes: [docs/design/SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md).

## Supported domain declarations and limitations

**Supported (verified):** top-level, non-generic, `partial` classes.

**Not supported today:**

- Nested domain types (diagnostic **SMARTENUM006**; no source is generated)
- Generic domain types
- Non-`partial` domains (**SMARTENUM001**)

## Package architecture

| Project | Role |
| --- | --- |
| `src/SmartEnum` | Core runtime (`IsPackable=false`; restore id `SmartEnum.Core` only to avoid solution ambiguity) |
| `src/SmartEnum.Generators` | Roslyn generator (`IsPackable=false`) |
| `src/SmartEnum.Packaging` | Produces the shipping `SmartEnum` nupkg |
| `src/SmartEnum.SystemTextJson` | Optional System.Text.Json converters (`net10.0`; references Core; not published yet) |

Core and Generator do **not** `ProjectReference` each other. Packaging gathers `GetTargetPath` / documentation outputs into one package. Decision record: [ADR-006](docs/architecture/decisions/ADR-006-single-nuget-package-distribution.md).

System.Text.Json support lives in a **separate** integration package so Core keeps zero System.Text.Json dependencies ([ADR-007](docs/architecture/decisions/ADR-007-system-text-json-integration-package.md)). EF Core conversion is **not** implemented (planned separately).

## System.Text.Json integration (`SmartEnum.SystemTextJson`)

Optional package id **`SmartEnum.SystemTextJson`** (`src/SmartEnum.SystemTextJson`, TFM `net10.0`). It references Core and provides explicit converters for SmartEnum domain types. **It is not published to NuGet.org yet**—consume it from this repository (project reference) until a release is cut. Publishing enablement (pack metadata, CI validation, dedicated workflow) is documented in [docs/release/nuget-stj-preview-checklist.md](docs/release/nuget-stj-preview-checklist.md). Core Trusted Publishing does **not** authorize this package.

### Serialization modes

| Mode | Selection | Behavior |
| --- | --- | --- |
| **Name** (default) | `SmartEnumJsonConverterMode.Name` or omit | Writes `Name` as a JSON string; resolves with ordinal, case-sensitive `TryFromName`. Unknown / empty / whitespace-only names → `JsonException`. Non-string tokens → `JsonException`. |
| **Value** | `SmartEnumJsonConverterMode.Value` | Writes the underlying `Value`. Supported `TValue` types: **`int`** and **`string` only**. Other `TValue` types throw `NotSupportedException` at converter construction. Invalid tokens / unknown values → `JsonException`. |

Name mode works for any Core `TValue`; Value mode does **not** (unsupported `TValue` → `NotSupportedException` at construction).

### Registration

```csharp
using System.Text.Json;
using SmartEnum.SystemTextJson;

var options = new JsonSerializerOptions();

// Name mode (default)
options.AddSmartEnumConverter<OrderStatus, int>();

// Value mode
options.AddSmartEnumConverter<OrderStatus, int>(
    SmartEnumJsonConverterMode.Value);
```

- Registration is explicit and generic (`TEnum`, `TValue`).
- The extension returns the **same** `JsonSerializerOptions` instance (fluent).
- Register while options are mutable; read-only options throw `InvalidOperationException`.
- Registering the same domain twice (or any converter whose `CanConvert` returns true for that domain) throws `InvalidOperationException`.
- There is **no** converter factory and **no** attribute-based registration.

### `JsonSerializerContext` (source generation)

Verified sequence (Metadata generation):

1. Create a mutable `JsonSerializerOptions`.
2. Call `AddSmartEnumConverter` for each domain.
3. Construct a generated `JsonSerializerContext` with **that same** options instance.
4. Serialize / deserialize with the context’s generated `JsonTypeInfo`.

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using SmartEnum.SystemTextJson;

public sealed class OrderInfo
{
    public required OrderStatus Status { get; set; }
}

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(OrderInfo))]
internal partial class AppJsonContext : JsonSerializerContext
{
}

var options = new JsonSerializerOptions();
options.AddSmartEnumConverter<OrderStatus, int>();

var context = new AppJsonContext(options);

string json = JsonSerializer.Serialize(
    new OrderInfo { Status = OrderStatus.Pending },
    context.OrderInfo);

OrderInfo? result = JsonSerializer.Deserialize(json, context.OrderInfo);
```

**Verified:** Metadata mode; DTO properties; collections of SmartEnum values; Metadata + Serialization generation smoke-tested with custom converters via the **metadata path**.

**Not claimed:** custom-converter execution on the generated Serialization **fast path**; Serialization-only (`JsonSourceGenerationMode.Serialization`) generation support.

### Null behavior

`HandleNull` is **not** overridden. System.Text.Json reference-type defaults apply: JSON `null` deserializes to `null`; a null SmartEnum reference serializes as JSON `null`.

### Compatibility and limitations

| Topic | Status |
| --- | --- |
| Target framework | `net10.0` |
| NuGet publication | **Not published** (in-repo enablement only; see [nuget-stj-preview-checklist.md](docs/release/nuget-stj-preview-checklist.md)) |
| Value mode `TValue` | `int` and `string` only |
| AOT for this package | **Not verified** — do not inherit Core M2.11 claims |
| Trimming for this package | **Not verified** — do not inherit Core M2.11 claims |
| Serialization-only source generation | **Not supported / not claimed** |

Decision record: [ADR-007](docs/architecture/decisions/ADR-007-system-text-json-integration-package.md).

## Build and test

```powershell
git clone https://github.com/fdeniz07/SmartEnum.git
cd SmartEnum
dotnet restore SmartEnum.slnx
dotnet build SmartEnum.slnx -c Release --no-restore
dotnet test SmartEnum.slnx -c Release --no-build
```

`global.json` pins SDK `10.0.404` (`rollForward`: `latestFeature`, `allowPrerelease`: `false`). Tests use Microsoft.Testing.Platform. CI runs on GitHub Actions (`.github/workflows/ci.yml`).

## Repository layout

```text
SmartEnum/
├── assets/branding/                       # Logo, symbol, package icon
├── src/
│   ├── SmartEnum/                         # Core runtime
│   ├── SmartEnum.Generators/              # Source generator
│   ├── SmartEnum.Packaging/               # Shipping NuGet package project
│   └── SmartEnum.SystemTextJson/          # Optional System.Text.Json converters
├── tests/
│   ├── unit/SmartEnum.Tests/
│   ├── unit/SmartEnum.SystemTextJson.Tests/
│   ├── generators/SmartEnum.Generators.Tests/
│   └── integration/
│       ├── SmartEnum.Generator.IntegrationTests/
│       └── SmartEnum.Package.IntegrationTests/
├── docs/
│   ├── USAGE.md
│   ├── USAGE.tr.md
│   ├── release/nuget-preview-checklist.md
│   ├── release/nuget-stj-preview-checklist.md
│   ├── architecture/decisions/            # ADRs (including ADR-006, ADR-007) + .tr.md counterparts
│   └── design/
│       ├── SOURCE_GENERATOR.md
│       ├── SOURCE_GENERATOR.tr.md
│       ├── REGISTRY.md
│       └── REGISTRY.tr.md
├── .github/workflows/ci.yml
├── .github/workflows/publish-nuget.yml
├── .github/workflows/publish-nuget-stj.yml
├── global.json
├── LICENSE
├── README.md
├── README.tr.md
└── SmartEnum.slnx
```

## Documentation

| Document | Content |
| --- | --- |
| [docs/USAGE.md](docs/USAGE.md) | Consumer usage, lookup, equality, limitations |
| [docs/release/nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md) | Core preview pack / symbol validation checklist |
| [docs/release/nuget-stj-preview-checklist.md](docs/release/nuget-stj-preview-checklist.md) | STJ preview pack / publish readiness checklist (**not published**) |
| [docs/release/versioning-and-support.md](docs/release/versioning-and-support.md) | SemVer and support expectations |
| [docs/design/SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md) | Generator design and diagnostics |
| [docs/architecture/decisions/README.md](docs/architecture/decisions/README.md) | Accepted ADRs |
| [ADR-006](docs/architecture/decisions/ADR-006-single-nuget-package-distribution.md) | Single NuGet package distribution |
| [ADR-007](docs/architecture/decisions/ADR-007-system-text-json-integration-package.md) | System.Text.Json integration package |
| [ROADMAP.md](ROADMAP.md) | Milestone plan and status |
| [MANIFEST.md](MANIFEST.md) | Repository technical inventory |

## Contributing

- [Contributing guide](CONTRIBUTING.md)
- [Code of Conduct](CODE_OF_CONDUCT.md)
- [Security policy](SECURITY.md)
- [Maintainers](MAINTAINERS.md)

## License

SmartEnum is licensed under the [MIT License](LICENSE).

## Acknowledgements

SmartEnum is an independent implementation. It does not copy source code from Ardalis.SmartEnum or other Smart Enum libraries.
