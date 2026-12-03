# SmartEnum Repository Manifest

Technical inventory and navigation contract for this repository. For product direction see [ROADMAP.md](ROADMAP.md). For end-user introduction see [README.md](README.md).

## 1. Repository purpose

SmartEnum is a lightweight Smart Enum library for .NET: named, typed values with compile-time instance discovery, a validated registry, lookup APIs, and value-based equality—without reflection-based discovery or manual registration.

## 2. Package identity and current version

| Field | Value | Source |
| --- | --- | --- |
| Shipping `PackageId` | `SmartEnum` | [`src/SmartEnum.Packaging/SmartEnum.Packaging.csproj`](src/SmartEnum.Packaging/SmartEnum.Packaging.csproj) |
| Shipping `Version` | `1.0.0-preview.1` | [`src/ShippingPackageVersion.props`](src/ShippingPackageVersion.props) (imported by Packaging + SystemTextJson) |
| Core restore id (not shipping) | `SmartEnum.Core` (`IsPackable=false`) | [`src/SmartEnum/SmartEnum.csproj`](src/SmartEnum/SmartEnum.csproj) |
| Generator packable | `false` | [`src/SmartEnum.Generators/SmartEnum.Generators.csproj`](src/SmartEnum.Generators/SmartEnum.Generators.csproj) |
| STJ package id (in-repo; **not published**) | `SmartEnum.SystemTextJson` | [`src/SmartEnum.SystemTextJson/SmartEnum.SystemTextJson.csproj`](src/SmartEnum.SystemTextJson/SmartEnum.SystemTextJson.csproj); version from `ShippingPackageVersion.props` |
| STJ publish workflow (in-repo; **not executed**) | `.github/workflows/publish-nuget-stj.yml` | Tag `stj-v1.0.0-preview.1`; nupkg-only; checklist [docs/release/nuget-stj-preview-checklist.md](docs/release/nuget-stj-preview-checklist.md) |

**Publication:** Preview packaging is implemented in-repo and `SmartEnum` `1.0.0-preview.1` is published on NuGet.org: [NuGet package page](https://www.nuget.org/packages/SmartEnum/1.0.0-preview.1). See [docs/release/nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md) and [ROADMAP.md](ROADMAP.md) (M2.10). **`SmartEnum.SystemTextJson` remains not published**; Core Trusted Publishing does **not** authorize STJ.

## 3. Supported target frameworks

| Project | `TargetFramework` |
| --- | --- |
| `src/SmartEnum` | `net10.0` |
| `src/SmartEnum.Packaging` | `net10.0` |
| `src/SmartEnum.SystemTextJson` | `net10.0` |
| `src/SmartEnum.Generators` | `netstandard2.0` |
| All test projects under `tests/` | `net10.0` |

SDK pin: [`global.json`](global.json) → `10.0.404`.

## 4. Project inventory

| Path | Responsibility |
| --- | --- |
| `src/SmartEnum/` | Core runtime (`SmartEnum<,>`, registry, validation exception) |
| `src/SmartEnum.Generators/` | Incremental Roslyn source generator + diagnostics |
| `src/SmartEnum.Packaging/` | Produces shipping nupkg; post-pack Core snupkg via `create-core-snupkg.ps1` |
| `src/ShippingPackageVersion.props` | Shared shipping `<Version>` for Packaging and SystemTextJson |
| `src/SmartEnum.SystemTextJson/` | Optional System.Text.Json converters; references Core; keep STJ out of Core ([ADR-007](docs/architecture/decisions/ADR-007-system-text-json-integration-package.md)); post-pack shipping-dependency inject |
| `tests/unit/SmartEnum.Tests/` | Core unit tests |
| `tests/unit/SmartEnum.SystemTextJson.Tests/` | STJ converter, registration, null, Metadata / Metadata+Serialization source-gen tests |
| `tests/generators/SmartEnum.Generators.Tests/` | Generator driver / Verify snapshot tests |
| `tests/integration/SmartEnum.Generator.IntegrationTests/` | Real compile with Analyzer project reference |
| `tests/integration/SmartEnum.Package.IntegrationTests/` | Packs the shipping package and consumes it from a local feed |

Solution entry: [`SmartEnum.slnx`](SmartEnum.slnx).

## 5. Public API and extension points

**Implemented** (Core assembly):

- `SmartEnum<TEnum, TValue>` — `Name`, `Value`, `Registry`, `List`, `FromName` / `FromValue`, `TryFrom*` / `Contains*`, equality operators / `IEquatable<TEnum>`
- `SmartEnumRegistry<TEnum, TValue>` — public type; `Items`; reached via `SmartEnum<,>.Registry` ([ADR-004](docs/architecture/decisions/ADR-004-registry-public-access.md))
- `SmartEnumValidationException`
- `SmartEnum.Internal.ISmartEnumGenerated<TSelf>` — public generator contract (`EditorBrowsable.Never`); consumers must **not** implement it manually

**Implemented** (`SmartEnum.SystemTextJson` assembly — in-repo M2.13 complete; **not published** to NuGet.org; [ADR-007](docs/architecture/decisions/ADR-007-system-text-json-integration-package.md)):

- `SmartEnumJsonConverterMode` — `Name` (default), `Value`
- `SmartEnumJsonConverter<TEnum, TValue>` — Name / Value modes; Value mode limited to `int` / `string` `TValue`
- `SmartEnumJsonSerializerOptionsExtensions.AddSmartEnumConverter<TEnum, TValue>` — explicit registration + duplicate/`CanConvert` protection
- Main sources: `SmartEnumJsonConverter.cs`, `SmartEnumJsonConverterMode.cs`, `SmartEnumJsonSerializerOptionsExtensions.cs`
- Pack: post-pack inject of shipping `SmartEnum` dependency (`inject-shipping-dependency.ps1`); no `SmartEnum.Core` pack dependency; Core assembly not embedded; PackageReadmeFile/PackageIcon aligned with Core; nupkg-only (`IncludeSymbols=false`)
- Tests: `tests/unit/SmartEnum.SystemTextJson.Tests/` (unit + Metadata `JsonSerializerContext` + Metadata\|Serialization smoke)
- CI: `ci.yml` packs STJ to `artifacts/nuget-stj/`, validates nuspec/contents, runs clean local-feed consumer (`CONSUMER_OK`)
- Publish path: [`.github/workflows/publish-nuget-stj.yml`](.github/workflows/publish-nuget-stj.yml) present; tag/Trusted Publishing/publication **not** executed

**Native AOT for `SmartEnum.SystemTextJson`:** **open follow-up / not verified** — do **not** claim STJ NativeAOT. Core M2.11 `linux-x64` evidence does **not** apply.

**Trimming for `SmartEnum.SystemTextJson`:** **not verified** — do **not** claim STJ trimming. Core M2.11 trim evidence does **not** apply.

**Planned** (not implemented): optional `SmartEnum.EntityFrameworkCore` package ([README.md](README.md)).

**Deferred:** `Find*` APIs ([ADR-005](docs/architecture/decisions/ADR-005-lookup-and-equality.md)).

**Rejected (this version):** Case-insensitive name lookup ([ADR-005](docs/architecture/decisions/ADR-005-lookup-and-equality.md)).

## 6. Generator architecture

- Incremental source generator discovers `public static readonly` instances on top-level `partial` SmartEnum domains.
- Emits `ISmartEnumGenerated<T>` implementation; no production `ModuleInitializer` discovery.
- Diagnostics: **SMARTENUM001**–**SMARTENUM006** (`src/SmartEnum.Generators/SmartEnumDiagnostics.cs`).
- Nested domains rejected (**SMARTENUM006**); open generic domains unsupported.
- Design notes: [docs/design/SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md); decision: [ADR-002](docs/architecture/decisions/ADR-002-instance-discovery.md).

### Native AOT and trimming status

**Validated** for the documented .NET 10 `linux-x64` Release consumer scenarios (package integration tests + dedicated CI):

| Item | Value |
| --- | --- |
| SDK | `10.0.404` |
| Target framework | `net10.0` |
| Configuration | Release |
| RID | `linux-x64` |
| Trim | `PublishTrimmed=true`, `TrimMode=full`, self-contained; published executable runtime probe `PROBE_OK`; zero trim warnings in WP2 inventory |
| Native AOT | `PublishAot=true`, self-contained; native executable runtime probe `PROBE_OK`; AOT warning policy passed |
| Package consumption | Repository-built NuGet package via `PackageReference` / isolated local feed |
| Workflow | [`AOT and Trimming Validation`](.github/workflows/aot-trimming-validation.yml) on `ubuntu-24.04` |
| Evidence | Actions run [`46275499413`](https://github.com/fdeniz07/SmartEnum/actions/runs/46275499413); PR [#8](https://github.com/fdeniz07/SmartEnum/pull/8) |

**Not yet validated:** Windows RID, macOS RID, other Linux architectures, other SDK/TFM combinations, all consumer-defined `TValue` types, or every SmartEnum usage pattern. Do **not** read this as universal Native AOT or trimming compatibility.

Design notes: [docs/design/SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md) §14; roadmap: [ROADMAP.md](ROADMAP.md) (M2.11).

## 7. Package composition

Shipping package `SmartEnum` (`1.0.0-preview.1`) includes:

| Path in nupkg | Content |
| --- | --- |
| `lib/net10.0/SmartEnum.dll` | Core runtime |
| `lib/net10.0/SmartEnum.xml` | XML docs |
| `analyzers/dotnet/cs/SmartEnum.Generators.dll` | Generator |
| `analyzers/dotnet/cs/SmartEnum.Generators.pdb` | Generator symbols |
| `README.md` | Package readme |
| `package-icon.png` | Package icon |

Companion **`.snupkg`**: Core portable PDB at `lib/net10.0/SmartEnum.pdb` (`packageType` `SymbolsPackage`). Decision: [ADR-006](docs/architecture/decisions/ADR-006-single-nuget-package-distribution.md).

## 8. Build, test, and pack commands

From the repository root (SDK from `global.json`):

```powershell
dotnet restore SmartEnum.slnx
dotnet build SmartEnum.slnx -c Release --no-restore
dotnet test SmartEnum.slnx -c Release --no-build
dotnet pack src/SmartEnum.Packaging/SmartEnum.Packaging.csproj -c Release --no-build -o ./artifacts/nuget
```

Expected outputs: `SmartEnum.1.0.0-preview.1.nupkg` and `SmartEnum.1.0.0-preview.1.snupkg`.
Operational checklist: [docs/release/nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md).

## 9. CI workflows and required check

| Item | Value |
| --- | --- |
| Workflow file | [`.github/workflows/ci.yml`](.github/workflows/ci.yml) |
| Job / required check name | **Build and test** |
| Triggers | `pull_request` / `push` to `main`, `workflow_dispatch` |
| Behavior | Restore, Release build, test projects (including STJ), Core pack + STJ pack, layout smoke validation, STJ clean consumer, upload Core NuGet artifacts |
| Publish | **Not** performed by CI |

Branch protection on `main` requires **Build and test** (see [CONTRIBUTING.md](CONTRIBUTING.md)).

| Item | Value |
| --- | --- |
| Dedicated AOT/trim workflow | [`.github/workflows/aot-trimming-validation.yml`](.github/workflows/aot-trimming-validation.yml) (`AOT and Trimming Validation`) |
| Runner | `ubuntu-24.04` |
| Behavior | Installs `clang` + `zlib1g-dev`, runs generator integration tests and the full package integration suite (trimmed + Native AOT publish/run) |
| Required branch-protection check | **Not** claimed by this inventory; treat as a separate check unless maintainers configure otherwise |

## 10. Documentation map

| Document | Content |
| --- | --- |
| [README.md](README.md) | Overview, quick start, package status |
| [README.tr.md](README.tr.md) | Turkish counterpart of [README.md](README.md) |
| [docs/USAGE.md](docs/USAGE.md) | Consumer usage, lookup, equality, limitations |
| [docs/USAGE.tr.md](docs/USAGE.tr.md) | Turkish counterpart of [docs/USAGE.md](docs/USAGE.md) |
| [docs/design/SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md) | Generator design |
| [docs/design/SOURCE_GENERATOR.tr.md](docs/design/SOURCE_GENERATOR.tr.md) | Turkish counterpart of [docs/design/SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md) |
| [docs/design/REGISTRY.md](docs/design/REGISTRY.md) | Registry behavior notes |
| [docs/design/REGISTRY.tr.md](docs/design/REGISTRY.tr.md) | Turkish counterpart of [docs/design/REGISTRY.md](docs/design/REGISTRY.md) |
| [docs/release/nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md) | Core preview pack / publish checklist |
| [docs/release/nuget-stj-preview-checklist.md](docs/release/nuget-stj-preview-checklist.md) | STJ preview pack / publish readiness (**not published**) |
| [docs/release/versioning-and-support.md](docs/release/versioning-and-support.md) | SemVer and support |
| [docs/architecture/decisions/README.md](docs/architecture/decisions/README.md) | ADR index |
| [ADR-007](docs/architecture/decisions/ADR-007-system-text-json-integration-package.md) | System.Text.Json integration package |

## 11. ADR and governance locations

| Path | Role |
| --- | --- |
| [ROADMAP.md](ROADMAP.md) | Milestone direction and status |
| [MANIFEST.md](MANIFEST.md) | This inventory |
| [docs/architecture/decisions/](docs/architecture/decisions/) | ADR-002 through ADR-007 (Accepted) |
| [docs/architecture/decisions/ADR-002-instance-discovery.tr.md](docs/architecture/decisions/ADR-002-instance-discovery.tr.md) | Turkish counterpart of [ADR-002](docs/architecture/decisions/ADR-002-instance-discovery.md) |
| [docs/architecture/decisions/ADR-003-smart-enum-registry-validation.tr.md](docs/architecture/decisions/ADR-003-smart-enum-registry-validation.tr.md) | Turkish counterpart of [ADR-003](docs/architecture/decisions/ADR-003-smart-enum-registry-validation.md) |
| [docs/architecture/decisions/ADR-004-registry-public-access.tr.md](docs/architecture/decisions/ADR-004-registry-public-access.tr.md) | Turkish counterpart of [ADR-004](docs/architecture/decisions/ADR-004-registry-public-access.md) |
| [docs/architecture/decisions/ADR-005-lookup-and-equality.tr.md](docs/architecture/decisions/ADR-005-lookup-and-equality.tr.md) | Turkish counterpart of [ADR-005](docs/architecture/decisions/ADR-005-lookup-and-equality.md) |
| [docs/architecture/decisions/ADR-006-single-nuget-package-distribution.tr.md](docs/architecture/decisions/ADR-006-single-nuget-package-distribution.tr.md) | Turkish counterpart of [ADR-006](docs/architecture/decisions/ADR-006-single-nuget-package-distribution.md) |
| [docs/architecture/decisions/ADR-007-system-text-json-integration-package.tr.md](docs/architecture/decisions/ADR-007-system-text-json-integration-package.tr.md) | Turkish counterpart of [ADR-007](docs/architecture/decisions/ADR-007-system-text-json-integration-package.md) |
| [SECURITY.md](SECURITY.md) | Vulnerability reporting / support table |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Contribution and PR workflow |
| [CONTRIBUTING.tr.md](CONTRIBUTING.tr.md) | Turkish counterpart of [CONTRIBUTING.md](CONTRIBUTING.md) |
| [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md) | Conduct |
| [MAINTAINERS.md](MAINTAINERS.md) | Maintainer |

## 12. Release workflow entry points

| Entry | Status |
| --- | --- |
| Local / CI pack path | **Implemented** — Packaging project + `ci.yml` (Core + STJ pack validation) |
| Publish workflow (Core) | **Implemented** — [`.github/workflows/publish-nuget.yml`](.github/workflows/publish-nuget.yml) (tag `v1.0.0-preview.1` only; actions pinned to full commit SHAs) |
| Publish workflow (STJ) | **Implemented in-repo; not executed** — [`.github/workflows/publish-nuget-stj.yml`](.github/workflows/publish-nuget-stj.yml) (tag `stj-v1.0.0-preview.1` only; nupkg-only; no Core pack/push) |
| Package identity for Core publish | `SmartEnum` / `1.0.0-preview.1` — `ShippingPackageVersion.props` is version source of truth; workflow validates tag ↔ Version |
| Package identity for STJ publish | `SmartEnum.SystemTextJson` / `1.0.0-preview.1` — same props; workflow validates PackageId + Version; **not published** |
| Authentication | NuGet Trusted Publishing / GitHub OIDC via pinned `NuGet/login` (`v1.2.0` SHA); Environment secret `NUGET_USER` (profile name, not email) |
| Artifact integrity (Core) | SHA-256 + exact three-file set (`nupkg`, `snupkg`, `SHA256SUMS.txt`) on publish and release jobs; nupkg push uses `--no-symbols`, snupkg is a separate second push |
| Artifact integrity (STJ) | SHA-256 + exact two-file set (`nupkg`, `SHA256SUMS.txt`); push uses `--no-symbols`; no snupkg |
| Partial publish ops | [docs/release/partial-nuget-publish-runbook.md](docs/release/partial-nuget-publish-runbook.md) (Core) |
| STJ checklist | [docs/release/nuget-stj-preview-checklist.md](docs/release/nuget-stj-preview-checklist.md) |
| Tag `v1.0.0-preview.1` | **Created** — Core publish trigger used |
| Tag `stj-v1.0.0-preview.1` | **Not created** |
| GitHub Environment `nuget-production` | **Configured** (maintainer-confirmed via GitHub UI) — required reviewer `@fdeniz07`; prevent self-review disabled; admin bypass disabled; wait timer disabled; deployment tag restriction historically for Core `v1.0.0-preview.1` (owner must confirm STJ tag allowance before STJ publish); secret `NUGET_USER` exists (NuGet.org profile username, not an API key; value not independently validated here) |
| NuGet Trusted Publishing policy (Core) | **Configured / Active** (maintainer-confirmed via GitHub UI) — `SmartEnumPolicy`; owner `fdeniz07`; package scope `SmartEnum`; GitHub Actions; repo `fdeniz07/SmartEnum`; workflow `publish-nuget.yml`; environment `nuget-production` |
| NuGet Trusted Publishing policy (STJ) | **Not configured** — required manual WP5: Package ID `SmartEnum.SystemTextJson`, Repository `fdeniz07/SmartEnum`, Workflow `publish-nuget-stj.yml`, Environment `nuget-production`. Core policy does **not** authorize STJ. |
| NuGet.org Core `1.0.0-preview.1` | **Published** — [package page](https://www.nuget.org/packages/SmartEnum/1.0.0-preview.1) |
| NuGet.org STJ `1.0.0-preview.1` | **Not published** |
| GitHub Release after Core NuGet.org success | **Created** — [release `v1.0.0-preview.1`](https://github.com/fdeniz07/SmartEnum/releases/tag/v1.0.0-preview.1) |
| GitHub Release for STJ | **Not created** |

Native AOT / trimming validation (M2.11) is **implemented** for scoped Core `linux-x64` evidence and is **not** a gate of the NuGet preview publish workflows. STJ AOT/trim remain unverified. See §5–§6 and [ROADMAP.md](ROADMAP.md).

## 13. Security and contribution

- Report vulnerabilities privately via GitHub Private Vulnerability Reporting — [SECURITY.md](SECURITY.md).
- Contributions via Issues / Pull Requests against `main`; required CI check **Build and test** — [CONTRIBUTING.md](CONTRIBUTING.md).
- Sole maintainer: Fatih Deniz (`@fdeniz07`) — [MAINTAINERS.md](MAINTAINERS.md).
- License: [LICENSE](LICENSE) (MIT).
