# Contributing to SmartEnum

English | [Türkçe](CONTRIBUTING.tr.md)

Thank you for your interest in contributing. Community contributions are welcome through GitHub Issues and Pull Requests.

The sole maintainer is **Fatih Deniz** (`@fdeniz07`). See [MAINTAINERS.md](MAINTAINERS.md).

By participating, you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md). To report a security vulnerability, use [SECURITY.md](SECURITY.md)—do not open a public Issue or Pull Request for security reports.

## Prerequisites

- **.NET SDK 10.0.404**, as pinned in [`global.json`](global.json)
  - `rollForward` is `latestFeature`
  - `allowPrerelease` is `false`
- Git
- Development is supported on **Windows**, **Linux**, and **macOS**

Install the SDK from [.NET downloads](https://dotnet.microsoft.com/download) so that `dotnet --version` resolves to a SDK compatible with `global.json`.

## Setup

```powershell
git clone https://github.com/fdeniz07/SmartEnum.git
cd SmartEnum
dotnet restore SmartEnum.slnx
```

## Build and test

From the repository root:

```powershell
dotnet restore SmartEnum.slnx
dotnet build SmartEnum.slnx -c Release --no-restore
dotnet test SmartEnum.slnx -c Release --no-build
```

These commands match the [README build and test](README.md#build-and-test) section. Continuous Integration runs the same quality gates on pull requests (see [`.github/workflows/ci.yml`](.github/workflows/ci.yml)).

### Test suites

| Project | Responsibility |
| --- | --- |
| `tests/unit/SmartEnum.Tests` | Core runtime unit tests |
| `tests/generators/SmartEnum.Generators.Tests` | Source generator driver tests |
| `tests/integration/SmartEnum.Generator.IntegrationTests` | Generator via Analyzer `ProjectReference` (in-repo integration) |
| `tests/integration/SmartEnum.Package.IntegrationTests` | NuGet package consumer isolation and package archive layout |

Consumer-facing behavior examples also align with [docs/USAGE.md](docs/USAGE.md).

## Coding conventions

[`.editorconfig`](.editorconfig) is authoritative for formatting, naming, and analyzer severities. Do not introduce conflicting local style overrides in a contribution.

## Pull request workflow

1. Prefer opening an Issue first for bugs and features (use the Issue forms).
2. Create a branch from an up-to-date `main`.
3. Make focused changes with tests and docs as needed.
4. Open a Pull Request against `main`.
5. Ensure CI passes. The required GitHub Actions check is named **Build and test**.

Changes targeting `main` must go through a pull request. Branch protection on the protected `main` branch blocks direct pushes to `main` and requires the status check named **Build and test**. This restriction applies to `main` only; feature and fix branches are used for development and pull requests.

## When an Architecture Decision Record (ADR) is required

Accepted ADRs under [docs/architecture/decisions/](docs/architecture/decisions/README.md) are authoritative for architectural decisions.

**ADR required** when a change would alter or conflict with:

- Instance discovery / source generation model
- Registry validation rules
- Public Registry, lookup, or equality API contracts
- NuGet packaging distribution shape (single package, analyzer layout, and related decisions)

Propose a new or updated ADR (English; Turkish counterparts use the `.tr.md` suffix where that pattern already exists). Do not silently contradict Accepted ADRs.

**ADR not required** for:

- Ordinary bug fixes that restore documented behavior
- Documentation-only changes
- Test-only changes

## Public API and breaking changes

- Call out public API impact in the Pull Request template.
- Additive vs breaking expectations follow [docs/release/versioning-and-support.md](docs/release/versioning-and-support.md).
- Preview APIs are not yet stabilized; still document intentional breaking changes in the PR.

## Documentation

| If you change… | Update… |
| --- | --- |
| Consumer-visible behavior | [docs/USAGE.md](docs/USAGE.md) and/or [README.md](README.md) as appropriate, **and** their Turkish counterparts ([docs/USAGE.tr.md](docs/USAGE.tr.md), [README.tr.md](README.tr.md)) in the same pull request |
| Generator design notes | [docs/design/SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md) (do not paste full specs into the PR description); update [docs/design/SOURCE_GENERATOR.tr.md](docs/design/SOURCE_GENERATOR.tr.md) when that counterpart exists |
| Registry design notes | [docs/design/REGISTRY.md](docs/design/REGISTRY.md); update [docs/design/REGISTRY.tr.md](docs/design/REGISTRY.tr.md) when that counterpart exists |
| Packaging preview release process | [docs/release/nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md) only when the PR is packaging-related |

Do not duplicate generator or registry specifications in `CONTRIBUTING.md`; link the design docs and ADRs instead.

### Bilingual documentation (required)

These rules are **contribution requirements**, not optional guidance. There is no automated English/Turkish synchronization checker; reviewers enforce the policy in pull requests.

- **English is authoritative.** English documentation is the source of truth for technical meaning, APIs, commands, versions, and claims.
- **Turkish is a maintained counterpart.** `.tr.md` files mirror English scope and must stay technically equivalent; do not add features, promises, or behavioral claims that are absent from English.
- **Same-PR updates.** Any change that updates consumer-facing English documentation ([README.md](README.md), [docs/USAGE.md](docs/USAGE.md), or this guide when it documents consumer-facing expectations) **must** include the matching Turkish updates ([README.tr.md](README.tr.md), [docs/USAGE.tr.md](docs/USAGE.tr.md), [CONTRIBUTING.tr.md](CONTRIBUTING.tr.md)) in the **same** pull request.
- **Parity when editing Turkish.** Changes that start from a Turkish document must preserve technical parity with the English source and keep identifiers, commands, paths, and code blocks aligned.
- **New consumer-facing docs.** New consumer-facing documentation must follow the bilingual convention: English primary file, Turkish `.tr.md` counterpart, and reciprocal language links near the title.
- **Track missing counterparts.** If an English document does not yet have a Turkish counterpart, that status must be recorded explicitly (for example as **Planned** in [MANIFEST.md](MANIFEST.md)) and must not be silently ignored when related English content changes.

## Further reading

- [README.md](README.md) / [README.tr.md](README.tr.md)
- [docs/USAGE.md](docs/USAGE.md) / [docs/USAGE.tr.md](docs/USAGE.tr.md)
- [Architecture Decision Records](docs/architecture/decisions/README.md)
- [Versioning and support](docs/release/versioning-and-support.md)
- [Security policy](SECURITY.md)
