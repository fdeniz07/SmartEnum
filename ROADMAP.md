# SmartEnum Roadmap

## Purpose and scope

This document is the authoritative **forward-looking planning** record for SmartEnum.

It tracks milestone status, planned and deferred work, and known gaps. It is **not** a release runbook and **not** a full technical inventory.

| Document | Role |
| --- | --- |
| [README.md](README.md) | Public introduction and user-facing navigation |
| [MANIFEST.md](MANIFEST.md) | Current repository structure and technical inventory |
| [docs/architecture/decisions/](docs/architecture/decisions/) | Architectural decisions (ADRs) |
| [docs/release/nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md) | Operational preview pack / publish checklist |
| [docs/release/versioning-and-support.md](docs/release/versioning-and-support.md) | SemVer and support expectations |
| [SECURITY.md](SECURITY.md) | Vulnerability reporting and supported versions |

Status labels used below: **Implemented**, **Partial**, **Planned**, **Deferred**, **Rejected (this version)**, **Unsupported**.

## Milestone numbering

SmartEnum planning uses three related tracks (vocabularies) that appear in repository history:

| Track | Where it appears | Meaning |
| --- | --- | --- |
| **Milestone 1 / 1.2 / 1.3** | Design docs and early ADRs (for example [docs/design/SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md), [ADR-002](docs/architecture/decisions/ADR-002-instance-discovery.md), [docs/design/REGISTRY.md](docs/design/REGISTRY.md)) | Core prototype phases: discovery, registry validation, public registry access |
| **R2 / R3** | [ADR-006](docs/architecture/decisions/ADR-006-single-nuget-package-distribution.md), [nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md) | Packaging distribution and package integration-test verification language |
| **M2.x (process)** | This roadmap (current governance) | Product / release process milestones after the core library and packaging baseline |

**Important:** The `M2.x` process numbering was **not** used consistently in earlier repository files. This roadmap introduces it as the current planning convention. Informal labels used only in chat or external process notes are **not** recorded here as official historical milestones.

## Completed work (evidence-backed)

Claims below are limited to what the repository currently evidences. Dates are omitted unless they appear in ADRs or commits.

| Area | Status | Evidence |
| --- | --- | --- |
| Compile-time instance discovery (no reflection discovery) | **Implemented** | [ADR-002](docs/architecture/decisions/ADR-002-instance-discovery.md); `src/SmartEnum.Generators/`; [docs/design/SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md) |
| Registry validation and uniqueness | **Implemented** | [ADR-003](docs/architecture/decisions/ADR-003-smart-enum-registry-validation.md); `src/SmartEnum/SmartEnumRegistry.cs` |
| Public `Registry` access | **Implemented** | [ADR-004](docs/architecture/decisions/ADR-004-registry-public-access.md); `SmartEnum<TEnum, TValue>.Registry` |
| Lookup and equality API | **Implemented** | [ADR-005](docs/architecture/decisions/ADR-005-lookup-and-equality.md); `src/SmartEnum/SmartEnum.cs`; unit tests under `tests/unit/SmartEnum.Tests/` |
| Single NuGet package (Core + generator) | **Implemented** | [ADR-006](docs/architecture/decisions/ADR-006-single-nuget-package-distribution.md) (`b568ead`); `src/SmartEnum.Packaging/`; package IT under `tests/integration/SmartEnum.Package.IntegrationTests/` |
| Preview packaging metadata, symbols, CI pack smoke | **Implemented** | Commit `9fb6487` (`feat: prepare SmartEnum NuGet release packaging`); `.github/workflows/ci.yml` pack + verify steps |
| Open-source community health files | **Implemented** | Squash commit `402866a` on `main` (`docs: add open source community health files`); PR [#2](https://github.com/fdeniz07/SmartEnum/pull/2) |
| Native AOT and trimming validation (`linux-x64`) | **Implemented** | PR [#8](https://github.com/fdeniz07/SmartEnum/pull/8); Actions run [`46275499413`](https://github.com/fdeniz07/SmartEnum/actions/runs/46275499413); see M2.11 below |
| System.Text.Json integration package (in-repo) | **Implemented** | [ADR-007](docs/architecture/decisions/ADR-007-system-text-json-integration-package.md); `src/SmartEnum.SystemTextJson/`; tests under `tests/unit/SmartEnum.SystemTextJson.Tests/`; see M2.13 below — package **not published**; publish enablement checklist [docs/release/nuget-stj-preview-checklist.md](docs/release/nuget-stj-preview-checklist.md); STJ NativeAOT verification remains open |

Generator diagnostics **SMARTENUM001–SMARTENUM006** are implemented in `src/SmartEnum.Generators/SmartEnumDiagnostics.cs`.

## Current milestone

### M2.13 — System.Text.Json integration package

| Field | Value |
| --- | --- |
| Status | **Implemented** — WP1–WP10.1 in-repo complete; M2.13-R2 WP1–WP4 publishing **enablement** in working tree; NuGet.org publication of STJ **not** done; STJ NativeAOT verification open |
| Decision | [ADR-007](docs/architecture/decisions/ADR-007-system-text-json-integration-package.md) (**Accepted**) |
| Project | `src/SmartEnum.SystemTextJson/` (`net10.0`, PackageId `SmartEnum.SystemTextJson`) |
| Tests | `tests/unit/SmartEnum.SystemTextJson.Tests/` |
| Shipping version source | [`src/ShippingPackageVersion.props`](src/ShippingPackageVersion.props) (shared with Packaging) |
| Publish workflow | [`.github/workflows/publish-nuget-stj.yml`](.github/workflows/publish-nuget-stj.yml) (tag `stj-v1.0.0-preview.1`; **not executed**) |
| Checklist | [docs/release/nuget-stj-preview-checklist.md](docs/release/nuget-stj-preview-checklist.md) |
| Branch work | M2.13 merged to `main`; R2 enablement awaits Product Owner commit/push authorization; STJ package **not** published |

**Completed in-repo (WP1–WP10.1):**

- Separate package scaffolding (Core remains free of System.Text.Json).
- Generic `SmartEnumJsonConverter<TEnum, TValue>` with Name (default) and Value modes.
- Value mode limited to `int` and `string` `TValue`.
- `AddSmartEnumConverter` registration extension with duplicate / `CanConvert` protection.
- Permanent unit and integration tests (Name/Value, registration, null, Core exception propagation).
- Metadata `JsonSerializerContext` integration (DTO properties + collections).
- Metadata + Serialization source-generation smoke test (metadata-path / converter behavior; fast path **not** claimed).
- Pack/consume validation: shipping dependency injects `SmartEnum` (not `SmartEnum.Core`); hardened concurrent-safe post-pack inject; clean local-feed consumer.
- Shared shipping version via `ShippingPackageVersion.props`.
- Documentation alignment: [README.md](README.md), [README.tr.md](README.tr.md), [MANIFEST.md](MANIFEST.md), this roadmap.
- CI includes STJ unit tests; Core pack verify remains separate.

**Completed in-repo (M2.13-R2 WP1–WP4 enablement — not a publication):**

- STJ package metadata: PackageReadmeFile (root README), PackageIcon, PackageReleaseNotes, `IncludeSymbols=false`.
- CI STJ pack to `artifacts/nuget-stj/`, nuspec/contents validation, clean local-feed consumer (`CONSUMER_OK`).
- Independent publish workflow `publish-nuget-stj.yml` (OIDC / `nuget-production` / nupkg-only / no Core pack or push).
- Separate release checklist documenting stages and manual Trusted Publishing prerequisite.

**Still open:**

- Manual WP5: NuGet.org Trusted Publishing policy for Package ID `SmartEnum.SystemTextJson`, Repository `fdeniz07/SmartEnum`, Workflow `publish-nuget-stj.yml`, Environment `nuget-production` (Core policy does **not** authorize STJ).
- Product Owner authorization to commit/push enablement, then create tag `stj-v1.0.0-preview.1` and publish.
- NuGet.org publication of `SmartEnum.SystemTextJson` and matching GitHub Release (post-publication docs = separate follow-up PR).
- Native AOT verification **for the integration package** (explicit follow-up; local Windows lacks `clang` / `zlib1g-dev` for the Package IT linux-x64 AOT path). Core M2.11 evidence does **not** transfer.
- Trimming verification **for the integration package** (not claimed; Core trim evidence does **not** transfer).

**Not claimed by this milestone:** Serialization-only source generation; converter factory; attribute-based registration; universal `TValue` Value mode; STJ NativeAOT; STJ trimming; STJ NuGet.org publication.

### M2.10 — First NuGet.org Preview Publish

| Field | Value |
| --- | --- |
| Status | **Implemented — preview publication completed** |
| Target package | `SmartEnum` `1.0.0-preview.1` ([Packaging.csproj](src/SmartEnum.Packaging/SmartEnum.Packaging.csproj)) |
| Git tag | `v1.0.0-preview.1` (**created**) |
| Authentication | NuGet Trusted Publishing / GitHub OIDC |
| Workflow | [`.github/workflows/publish-nuget.yml`](.github/workflows/publish-nuget.yml) (**Implemented** on `main`; exact tag `v1.0.0-preview.1`) |
| GitHub Environment | `nuget-production` (**Configured** — maintainer-confirmed via GitHub UI; not independently re-verified via repository/API access in this doc update) |
| Trusted Publishing policy | `SmartEnumPolicy` (**Active / Configured** — maintainer-confirmed via GitHub UI; package scope `SmartEnum`; provider GitHub Actions; repo `fdeniz07/SmartEnum`; workflow `publish-nuget.yml`; environment `nuget-production`) |
| NuGet.org publication | **Published** — [`SmartEnum` `1.0.0-preview.1`](https://www.nuget.org/packages/SmartEnum/1.0.0-preview.1) |
| GitHub Release | **Created** — [`v1.0.0-preview.1`](https://github.com/fdeniz07/SmartEnum/releases/tag/v1.0.0-preview.1) |

**Scope:** controlled first publication of `1.0.0-preview.1` to NuGet.org, then a GitHub Release only after successful NuGet publication. Native AOT / trimming validation is **out of scope** for M2.10.

**Implemented in-repo (workflow):** tag-gated validate → Environment-gated OIDC publish → GitHub Release jobs; third-party actions pinned to full commit SHAs (artifact actions on Node.js 24: upload-artifact v6 / download-artifact v7); SHA-256 + exact artifact-set checks on publish and release jobs; two-command publish (`nupkg` with `--no-symbols`, then `snupkg`); hard-fail on duplicate version (`--skip-duplicate` forbidden). Partial nupkg/snupkg failure procedure: [docs/release/partial-nuget-publish-runbook.md](docs/release/partial-nuget-publish-runbook.md). Present on `main` at `63c884be363a2119b2dff3be6b8af2ae266cdac3`.

**Configuration completed (outside git; maintainer-confirmed via GitHub UI):** Environment `nuget-production` — required reviewer `@fdeniz07`; prevent self-review disabled; administrator bypass disabled; wait timer disabled; deployment restricted to exact tag `v1.0.0-preview.1`; Environment secret `NUGET_USER` exists (NuGet.org profile username, not an API key; secret value is not exposed or independently validated here). NuGet Trusted Publishing policy `SmartEnumPolicy` is Active for owner `fdeniz07`, package `SmartEnum`, GitHub Actions, repository `fdeniz07/SmartEnum`, workflow `publish-nuget.yml`, environment `nuget-production`.

**Executed:** tag `v1.0.0-preview.1` was created and pushed, publish workflow `46218983224` (attempt 2) completed successfully, NuGet.org publication completed, and GitHub Release was created.

**Acceptance criteria (M2.10) — completed:**

- Tag `v1.0.0-preview.1` matches package version `1.0.0-preview.1`.
- Pre-publish validation (build, tests, pack, package integrity) succeeded.
- Publishing used Trusted Publishing (OIDC); no long-lived NuGet API key in the repository.
- Environment `nuget-production` approval gate was used for publish.
- Duplicate version push remains hard-fail (`--skip-duplicate` forbidden).
- `SmartEnum` `1.0.0-preview.1` (nupkg + snupkg) is available on NuGet.org.
- GitHub Release for `v1.0.0-preview.1` was created after successful publish.
- SourceLink IDE smoke test and symbol loading were verified after publication.
- Native AOT / trimming validation remains a separate milestone and is not claimed by this preview.

### M2.11 — Native AOT and trimming validation

| Field | Value |
| --- | --- |
| Status | **Implemented — scoped empirical validation completed** |
| SDK | `10.0.404` ([`global.json`](global.json)) |
| Target framework | .NET 10 (`net10.0`) |
| Configuration | Release |
| Validated RID | `linux-x64` only |
| Trim scenario | `PublishTrimmed=true`, `TrimMode=full`, self-contained |
| Native AOT scenario | `PublishAot=true`, self-contained native executable |
| Package consumption | Actual NuGet package via `PackageReference` (local feed in package integration tests) |
| Workflow | [`AOT and Trimming Validation`](.github/workflows/aot-trimming-validation.yml) on `ubuntu-24.04` |
| Evidence | GitHub Actions run [`46275499413`](https://github.com/fdeniz07/SmartEnum/actions/runs/46275499413) (**success**); PR [#8](https://github.com/fdeniz07/SmartEnum/pull/8) merge commit `cf3edd76cad3f18eff1c812ad6ceac9004bae7b1` |
| Source commit | `e2abf8e7fb08976693e7a375907548975f27bff9` |

**Scope:** Validate that a consumer application restoring the repository-built `SmartEnum` package can publish and run under trimmed and Native AOT settings for the documented .NET 10 `linux-x64` Release scenarios.

**Validated:**

- Trimmed publish + published executable runtime probe (`PROBE_OK`); WP2 warning inventory reported zero warnings.
- Native AOT publish on Ubuntu 24.04 + native executable runtime probe (`PROBE_OK`); AOT warning policy passed.
- Probe coverage: discovery, registry first/repeated access, `List` order/count, `From*` / `TryFrom*` / `Contains*`, equality/null comparisons, multi-domain inequality.

**Not claimed by this milestone:**

- Universal Native AOT or trimming compatibility.
- Windows / macOS RIDs or other Linux architectures.
- Other SDK versions or target frameworks.
- Every consumer-defined `TValue` or every SmartEnum usage pattern.
- Stable API guarantee or a new package version / NuGet republication.

**Acceptance criteria (M2.11) — completed for the scoped configuration above.** Regular CI **Build and test** and GitGuardian also succeeded on the PR; the dedicated AOT/trimming workflow remains a separate check and is not described here as a required branch-protection gate.

## Planned milestones

| Milestone | Status | Notes |
| --- | --- | --- |
| NuGet.org publication of `SmartEnum.SystemTextJson` | **Planned** | M2.13-R2 enablement (workflow + CI + checklist) in-repo; WP5 Trusted Publishing + tag/publish not done. |
| Additional RID / platform AOT-trim validation (Core) | **Planned** | Expand beyond the validated Core `linux-x64` matrix; see [MANIFEST.md](MANIFEST.md). |
| Native AOT verification for `SmartEnum.SystemTextJson` | **Planned** | Explicit open follow-up; separate from Core M2.11; do not claim STJ AOT. |
| Trimming verification for `SmartEnum.SystemTextJson` | **Planned** | Explicit open follow-up; do not claim STJ trimming. |
| `SmartEnum.EntityFrameworkCore` integration package | **Planned** | Not implemented in this repository. |

## Deferred capabilities

| Capability | Status | Evidence |
| --- | --- | --- |
| `Find*` lookup APIs | **Deferred** | [ADR-005](docs/architecture/decisions/ADR-005-lookup-and-equality.md) — Try methods already cover non-throwing lookup |

## Rejected for this version

| Capability | Status | Evidence |
| --- | --- | --- |
| Case-insensitive name lookup | **Rejected (this version)** | [ADR-005](docs/architecture/decisions/ADR-005-lookup-and-equality.md) |

## Technical debt and known gaps

| Gap | Status | Notes |
| --- | --- | --- |
| Version string duplication | **Partial** | Canonical shipping version is [`src/ShippingPackageVersion.props`](src/ShippingPackageVersion.props) (imported by Packaging + SystemTextJson). Package IT resolves via that props file. Remaining literals: `.github/workflows/ci.yml` artifact paths / snupkg checks, and tag/expected-version constants in `.github/workflows/publish-nuget.yml`. |
| Nested SmartEnum domains | **Unsupported (SMARTENUM006)** | Nested domains are rejected by the generator; no source is emitted ([README.md](README.md), [USAGE.md](docs/USAGE.md)). |
| Open-generic domains | Unsupported | Not supported today ([README.md](README.md), [USAGE.md](docs/USAGE.md)). |

NuGet.org publication of `1.0.0-preview.1` is **Implemented** under M2.10 above and is not an open technical-debt item. Provisional packaging and ADR-003 provisional-lookup wording are no longer listed here; see [ADR-002](docs/architecture/decisions/ADR-002-instance-discovery.md), [ADR-003](docs/architecture/decisions/ADR-003-smart-enum-registry-validation.md), [ADR-005](docs/architecture/decisions/ADR-005-lookup-and-equality.md), [ADR-006](docs/architecture/decisions/ADR-006-single-nuget-package-distribution.md), and [SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md).

## Links

- [MANIFEST.md](MANIFEST.md)
- [ADR index](docs/architecture/decisions/README.md)
- [Preview checklist](docs/release/nuget-preview-checklist.md)
- [Versioning and support](docs/release/versioning-and-support.md)
- [SECURITY.md](SECURITY.md)
- [CONTRIBUTING.md](CONTRIBUTING.md)
