# NuGet STJ preview release checklist

Checklist for preparing the **`SmartEnum.SystemTextJson`** preview package (`1.0.0-preview.1`).

This checklist records implementation readiness, pre-publish gates, and post-publish verification.
Completing local or CI validation items alone is **not** a public feed publish.
Keep package status as **not published** until NuGet.org and the GitHub Release are confirmed.

Related: [`.github/workflows/publish-nuget-stj.yml`](../../.github/workflows/publish-nuget-stj.yml),
[nuget-preview-checklist.md](nuget-preview-checklist.md) (Core — separate package / policy),
[versioning-and-support.md](versioning-and-support.md).

## Release identity

| Field | Value |
| --- | --- |
| Package ID | `SmartEnum.SystemTextJson` |
| Version | `1.0.0-preview.1` |
| Git tag (publish trigger) | `stj-v1.0.0-preview.1` |
| Workflow | `.github/workflows/publish-nuget-stj.yml` |
| Trigger | Exact tag push only (`stj-v1.0.0-preview.1`) — no branch push, PR, or `workflow_dispatch` publish path |
| GitHub Environment | `nuget-production` (required for the publish job; environment approval applies there) |
| Canonical version source | `src/ShippingPackageVersion.props` |
| Artifact shape | **nupkg-only** (no `.snupkg`) |
| Core dependency | Shipping `SmartEnum` `1.0.0-preview.1` (not `SmartEnum.Core`) |

Do **not** reuse Core tag `v1.0.0-preview.1` for this package.
Do **not** derive the package version with `${TAG#v}` (the STJ tag prefix is `stj-v`, not SemVer).

## Stage checklist (do not collapse these)

| Stage | Status meaning | Current |
| --- | --- | --- |
| Implementation merged | WP1–WP4 merged to `main` | Pending merge / Product Owner commit authorization |
| CI validation passed | `ci.yml` STJ pack + nuspec + clean consumer green on the release commit | Pending after merge |
| Publishing workflow present | `.github/workflows/publish-nuget-stj.yml` on `main` | Present in working tree (not yet published via tag) |
| Trusted Publishing policy active | Dedicated NuGet.org policy for **this** package id + workflow (WP5) | **Not done** — manual owner action |
| Tag authorized and created | Product Owner authorizes; tag `stj-v1.0.0-preview.1` exists on `main` | **Not created** |
| Package actually published | `SmartEnum.SystemTextJson` `1.0.0-preview.1` on NuGet.org | **Not published** |
| GitHub Release actually created | Prerelease for `stj-v1.0.0-preview.1` with STJ nupkg only | **Not created** |

## Version control

- [ ] `PackageId` is `SmartEnum.SystemTextJson`.
- [ ] `Version` is `1.0.0-preview.1` from `ShippingPackageVersion.props`.
- [ ] Working tree matches the intended release commit; no unrelated local edits.
- [ ] `git diff --check` is clean.
- [ ] Intended tag commit is on protected `main` history (workflow enforces ancestry at publish time).
- [ ] `.github/workflows/publish-nuget.yml` (Core) remains unchanged by this STJ enablement work.

## Package metadata

Verify in `src/SmartEnum.SystemTextJson/SmartEnum.SystemTextJson.csproj` and the packed `.nuspec`:

- [ ] Authors / description / MIT license expression
- [ ] `PackageProjectUrl` → repository URL
- [ ] `RepositoryUrl` / `RepositoryType` / `PublishRepositoryUrl`
- [ ] `PackageTags`: `smartenum;enum;dotnet;json;system-text-json`
- [ ] `Copyright`: `Copyright (c) Fatih Deniz`
- [ ] `PackageIcon`: `package-icon.png` (from `assets/branding/package-icon.png`)
- [ ] `PackageReadmeFile`: root `README.md` (Core packaging convention)
- [ ] `PackageReleaseNotes` accurate for verified capabilities only
- [ ] `IncludeSymbols` is `false` (nupkg-only preview)
- [ ] Exactly one dependency: `SmartEnum` `1.0.0-preview.1` on `net10.0`
- [ ] No `SmartEnum.Core` dependency
- [ ] No embedded Core assemblies

Release notes must describe: Name/Value converter modes; `AddSmartEnumConverter`; Metadata `JsonSerializerContext` support; dependency on `SmartEnum` `1.0.0-preview.1`; `.NET 10` / `net10.0`.

Do **not** claim for this package: NativeAOT; trimming; Serialization-only source-generation support.

## Local pack

From the repository root (SDK from `global.json`):

```powershell
dotnet restore SmartEnum.slnx
dotnet build SmartEnum.slnx -c Release --no-restore
dotnet pack src/SmartEnum.SystemTextJson/SmartEnum.SystemTextJson.csproj -c Release --no-build -o ./artifacts/nuget-stj
```

Expected output:

- `artifacts/nuget-stj/SmartEnum.SystemTextJson.1.0.0-preview.1.nupkg`

Must produce **zero** `.snupkg` files.

Local pack and CI pack artifacts are for validation only. They are **not** a NuGet.org publication.

## nupkg validation

Must contain:

- [ ] `lib/net10.0/SmartEnum.SystemTextJson.dll`
- [ ] `lib/net10.0/SmartEnum.SystemTextJson.xml`
- [ ] `README.md`
- [ ] `package-icon.png`

Must **not** contain:

- [ ] `SmartEnum.dll` / embedded Core assemblies
- [ ] `SmartEnum.Core` package identity / assets
- [ ] `Packaging.dll` / analyzer packaging artifacts
- [ ] Any `.snupkg` sibling in the STJ output folder

## Test requirements

- [ ] `dotnet test tests/unit/SmartEnum.Tests/SmartEnum.Tests.csproj -c Release`
- [ ] `dotnet test tests/unit/SmartEnum.SystemTextJson.Tests/SmartEnum.SystemTextJson.Tests.csproj -c Release`
- [ ] `dotnet test tests/generators/SmartEnum.Generators.Tests/SmartEnum.Generators.Tests.csproj -c Release`
- [ ] `dotnet test tests/integration/SmartEnum.Generator.IntegrationTests/SmartEnum.Generator.IntegrationTests.csproj -c Release`
- [ ] `dotnet test tests/integration/SmartEnum.Package.IntegrationTests/SmartEnum.Package.IntegrationTests.csproj -c Release`
- [ ] CI clean consumer (local feed with Core + STJ nupkg) prints / contains `CONSUMER_OK`

## Publish workflow (implemented in-repo; not yet executed)

The in-repo workflow [`.github/workflows/publish-nuget-stj.yml`](../../.github/workflows/publish-nuget-stj.yml) performs:

1. **validate** — tag identity (`stj-v1.0.0-preview.1`), `main` ancestry, PackageId/Version from props, build, tests (Core breadth + STJ unit tests where applicable), pack **only** STJ, layout checks, SHA-256, upload exact artifact set (`nupkg` + `SHA256SUMS.txt`).
2. **publish** — Environment `nuget-production`; OIDC (`id-token: write`); download + re-verify; push STJ `.nupkg` with `--no-symbols`; `--skip-duplicate` forbidden; **no** Core pack/push.
3. **github-release** — only after successful NuGet publication; prerelease title `SmartEnum.SystemTextJson 1.0.0-preview.1`; attach STJ nupkg only.

Default CI (`.github/workflows/ci.yml`) packs and validates STJ for review; that path does **not** publish to NuGet.org.

Pushes are **not** transactional; there is **no** automatic rollback.

## Authentication and Trusted Publishing (WP5 — manual; required before publish)

Authentication method is **decided**: NuGet Trusted Publishing via GitHub Actions OIDC.
A long-lived NuGet API key is **not** stored in the repository.

**The existing Core Trusted Publishing policy does not authorize this package.**

Create / activate a **dedicated** NuGet.org Trusted Publishing policy with:

| Field | Value |
| --- | --- |
| Package ID | `SmartEnum.SystemTextJson` |
| Repository | `fdeniz07/SmartEnum` |
| Workflow | `publish-nuget-stj.yml` |
| Environment | `nuget-production` |

Also confirm:

- [ ] Environment `nuget-production` protections and reviewers are as intended for an STJ tag publish
- [ ] `NUGET_USER` is set on `nuget-production` to the correct NuGet.org profile username
- [ ] Policy matches owner/repo/`publish-nuget-stj.yml`/`nuget-production` / package `SmartEnum.SystemTextJson`
- [ ] No long-lived NuGet API key has been introduced into repository secrets or files
- [ ] Operators understand Core policy `SmartEnumPolicy` / workflow `publish-nuget.yml` is **out of scope** for STJ

## NuGet.org pre-check (before authorizing public publish)

- [ ] Package id / version conflict check on NuGet.org for `SmartEnum.SystemTextJson` / `1.0.0-preview.1`
- [ ] Metadata and README review for public consumers
- [ ] Icon and license expression review
- [ ] Confirm nupkg-only (no symbol package) is intentional for this preview
- [ ] Confirm Core `SmartEnum` `1.0.0-preview.1` remains available (STJ depends on it)
- [ ] Product Owner authorization for tag `stj-v1.0.0-preview.1` only after WP5 policy is active

## Publication status for this preview

**`SmartEnum.SystemTextJson` `1.0.0-preview.1` is not published to NuGet.org.**

Do not mark this package published in README / MANIFEST / ROADMAP until a separate post-publication follow-up PR after successful NuGet.org publication and GitHub Release.

Native AOT / trimming for `SmartEnum.SystemTextJson` remain **out of scope** for this preview publication and are **not** claimed.
