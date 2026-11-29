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

Generator diagnostics **SMARTENUM001–SMARTENUM006** are implemented in `src/SmartEnum.Generators/SmartEnumDiagnostics.cs`.

## Current milestone

### M2.10 — First NuGet.org Preview Publish

| Field | Value |
| --- | --- |
| Status | **Partial — workflow implemented; Environment and Trusted Publishing configured; tag and publication pending** |
| Target package | `SmartEnum` `1.0.0-preview.1` ([Packaging.csproj](src/SmartEnum.Packaging/SmartEnum.Packaging.csproj)) |
| Git tag | `v1.0.0-preview.1` (**not created yet**) |
| Authentication | NuGet Trusted Publishing / GitHub OIDC |
| Workflow | [`.github/workflows/publish-nuget.yml`](.github/workflows/publish-nuget.yml) (**Implemented** on `main`; exact tag `v1.0.0-preview.1`) |
| GitHub Environment | `nuget-production` (**Configured** — maintainer-confirmed via GitHub UI; not independently re-verified via repository/API access in this doc update) |
| Trusted Publishing policy | `SmartEnumPolicy` (**Active / Configured** — maintainer-confirmed via GitHub UI; package scope `SmartEnum`; provider GitHub Actions; repo `fdeniz07/SmartEnum`; workflow `publish-nuget.yml`; environment `nuget-production`) |
| NuGet.org publication | **Not published** — no `1.0.0-preview.1` release claimed from this repository yet |
| GitHub Release | **Not created** — workflow creates a release only after both nupkg and snupkg pushes succeed |

**Scope:** controlled first publication of `1.0.0-preview.1` to NuGet.org, then a GitHub Release only after successful NuGet publication. Native AOT / trimming validation is **out of scope** for M2.10.

**Implemented in-repo (workflow):** tag-gated validate → Environment-gated OIDC publish → GitHub Release jobs; third-party actions pinned to full commit SHAs (artifact actions on Node.js 24: upload-artifact v6 / download-artifact v7); SHA-256 + exact artifact-set checks on publish and release jobs; two-command publish (`nupkg` with `--no-symbols`, then `snupkg`); hard-fail on duplicate version (`--skip-duplicate` forbidden). Partial nupkg/snupkg failure procedure: [docs/release/partial-nuget-publish-runbook.md](docs/release/partial-nuget-publish-runbook.md). Present on `main` at `63c884be363a2119b2dff3be6b8af2ae266cdac3`.

**Configuration completed (outside git; maintainer-confirmed via GitHub UI):** Environment `nuget-production` — required reviewer `@fdeniz07`; prevent self-review disabled; administrator bypass disabled; wait timer disabled; deployment restricted to exact tag `v1.0.0-preview.1`; Environment secret `NUGET_USER` exists (NuGet.org profile username, not an API key; secret value is not exposed or independently validated here). NuGet Trusted Publishing policy `SmartEnumPolicy` is Active for owner `fdeniz07`, package `SmartEnum`, GitHub Actions, repository `fdeniz07/SmartEnum`, workflow `publish-nuget.yml`, environment `nuget-production`.

**Still manual:** create and push tag `v1.0.0-preview.1` only after explicit Product Owner authorization to initiate the public preview publication workflow. Actual NuGet.org publication and GitHub Release have **not** been performed.

**Acceptance criteria (M2.10) — incomplete until publication:**

- Tag `v1.0.0-preview.1` matches package version `1.0.0-preview.1`.
- Pre-publish validation (build, tests, pack, package integrity) succeeds.
- Publishing uses Trusted Publishing (OIDC); no long-lived NuGet API key in the repository.
- Environment `nuget-production` requires approval by `@fdeniz07`; prevent self-review disabled; admin bypass disabled.
- Duplicate version push fails hard (no silent skip).
- `SmartEnum` `1.0.0-preview.1` (nupkg + snupkg) appears on NuGet.org.
- GitHub Release for `v1.0.0-preview.1` is created only after NuGet success.
- User-facing docs reflect published preview status without claiming stable or AOT support.

## Planned milestones

| Milestone | Status | Notes |
| --- | --- | --- |
| Native AOT and trimming validation | **Planned** | Architecture is AOT/trim-*oriented* ([ADR-002](docs/architecture/decisions/ADR-002-instance-discovery.md)); success is **not claimed**. Dedicated validation remains future work ([SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md) §14). |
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
| NuGet.org publication | **Partial** | Publish workflow implemented ([publish-nuget.yml](.github/workflows/publish-nuget.yml)); Environment `nuget-production` and Trusted Publishing policy `SmartEnumPolicy` configured (maintainer-confirmed); tag `v1.0.0-preview.1` / NuGet.org feed publish / GitHub Release still pending ([nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md); [partial-nuget-publish-runbook.md](docs/release/partial-nuget-publish-runbook.md)). |
| Nested SmartEnum domains | **Unsupported (SMARTENUM006)** | Nested domains are rejected by the generator; no source is emitted ([README.md](README.md), [USAGE.md](docs/USAGE.md)). |
| Open-generic domains | Unsupported | Not supported today ([README.md](README.md), [USAGE.md](docs/USAGE.md)). |

## Links

- [MANIFEST.md](MANIFEST.md)
- [ADR index](docs/architecture/decisions/README.md)
- [Preview checklist](docs/release/nuget-preview-checklist.md)
- [Versioning and support](docs/release/versioning-and-support.md)
- [SECURITY.md](SECURITY.md)
- [CONTRIBUTING.md](CONTRIBUTING.md)
