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

Generator diagnostics **SMARTENUM001–SMARTENUM006** are implemented in `src/SmartEnum.Generators/SmartEnumDiagnostics.cs`.

## Current milestone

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
| Additional RID / platform AOT-trim validation | **Planned** | Expand beyond the validated `linux-x64` matrix; see [MANIFEST.md](MANIFEST.md). |
| `SmartEnum.SystemTextJson` integration package | **Planned** | Mentioned in [README.md](README.md) as not in this repository; not implemented in Core. |
| `SmartEnum.EntityFrameworkCore` integration package | **Planned** | Same as above. |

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
| Version string duplication | **Partial** | `1.0.0-preview.1` appears in Packaging.csproj, `create-core-snupkg.ps1`, package IT fixture, and `.github/workflows/ci.yml`. Canonical shipping version is Packaging.csproj; centralization is not done yet. |
| Stale “provisional packaging” wording | **Partial** | [SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md) / [ADR-002](docs/architecture/decisions/ADR-002-instance-discovery.md) still describe packaging topology as provisional; [ADR-006](docs/architecture/decisions/ADR-006-single-nuget-package-distribution.md) is **Accepted** and implemented. |
| Stale ADR-003 provisional lookup note | **Partial** | [ADR-003](docs/architecture/decisions/ADR-003-smart-enum-registry-validation.md) provisional section still mentions public lookup helpers; those APIs are **Implemented** per ADR-005. |
| NuGet.org publication | **Implemented** | Workflow run `46218983224` (attempt 2) published `SmartEnum` `1.0.0-preview.1` (nupkg + snupkg) and created [GitHub Release `v1.0.0-preview.1`](https://github.com/fdeniz07/SmartEnum/releases/tag/v1.0.0-preview.1). |
| Nested SmartEnum domains | **Unsupported (SMARTENUM006)** | Nested domains are rejected by the generator; no source is emitted ([README.md](README.md), [USAGE.md](docs/USAGE.md)). |
| Open-generic domains | Unsupported | Not supported today ([README.md](README.md), [USAGE.md](docs/USAGE.md)). |

## Links

- [MANIFEST.md](MANIFEST.md)
- [ADR index](docs/architecture/decisions/README.md)
- [Preview checklist](docs/release/nuget-preview-checklist.md)
- [Versioning and support](docs/release/versioning-and-support.md)
- [SECURITY.md](SECURITY.md)
- [CONTRIBUTING.md](CONTRIBUTING.md)
