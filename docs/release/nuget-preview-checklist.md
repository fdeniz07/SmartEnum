# NuGet preview release checklist

Checklist for preparing the **`SmartEnum`** preview package (`1.0.0-preview.1`).

This checklist records both pre-publish validation and post-publish verification for `1.0.0-preview.1`.
Completing local or CI validation items alone is **not** a public feed publish.

Related: [`.github/workflows/publish-nuget.yml`](../../.github/workflows/publish-nuget.yml),
[partial-nuget-publish-runbook.md](partial-nuget-publish-runbook.md),
[versioning-and-support.md](versioning-and-support.md).

## Release identity

| Field | Value |
| --- | --- |
| Package ID | `SmartEnum` |
| Version | `1.0.0-preview.1` |
| Git tag (publish trigger) | `v1.0.0-preview.1` |
| Workflow | `.github/workflows/publish-nuget.yml` |
| Trigger | Exact tag push only (`v1.0.0-preview.1`) — no branch push, PR, or `workflow_dispatch` publish path |
| GitHub Environment | `nuget-production` (required for the publish job; environment approval applies there) |
| Canonical version source | `src/SmartEnum.Packaging/SmartEnum.Packaging.csproj` |

## Version control

- [ ] `PackageId` is `SmartEnum` (unchanged).
- [ ] `Version` is `1.0.0-preview.1` (unchanged for this preview).
- [ ] Working tree matches the intended release commit; no unrelated local edits.
- [ ] `git diff --check` is clean.
- [ ] Intended tag commit is on protected `main` history (workflow enforces ancestry at publish time).

## Package metadata

Verify in `src/SmartEnum.Packaging/SmartEnum.Packaging.csproj` and the packed `.nuspec`:

- [ ] Authors / description / MIT license expression
- [ ] `PackageProjectUrl` → repository URL
- [ ] `RepositoryUrl` / `RepositoryType` / `PublishRepositoryUrl`
- [ ] `PackageTags`: `smartenum;enum;dotnet;source-generator;roslyn`
- [ ] `Copyright`: `Copyright (c) Fatih Deniz`
- [ ] `PackageIcon`: `package-icon.png` (from `assets/branding/package-icon.png`)
- [ ] `PackageReadmeFile`: `README.md`
- [ ] `PackageReleaseNotes` present and accurate for a preview
- [ ] `net10.0` dependency group is empty (no runtime package dependencies)

## Local pack

From the repository root (SDK from `global.json`):

```powershell
dotnet restore SmartEnum.slnx
dotnet build SmartEnum.slnx -c Release --no-restore
dotnet pack src/SmartEnum.Packaging/SmartEnum.Packaging.csproj -c Release --no-build -o ./artifacts/nuget
```

Expected outputs:

- `artifacts/nuget/SmartEnum.1.0.0-preview.1.nupkg`
- `artifacts/nuget/SmartEnum.1.0.0-preview.1.snupkg`

Local pack and CI pack artifacts are for validation only. They are **not** a NuGet.org publication.

## nupkg validation

Must contain:

- [ ] `lib/net10.0/SmartEnum.dll`
- [ ] `lib/net10.0/SmartEnum.xml`
- [ ] `analyzers/dotnet/cs/SmartEnum.Generators.dll`
- [ ] `analyzers/dotnet/cs/SmartEnum.Generators.pdb`
- [ ] `README.md`
- [ ] `package-icon.png`

Must **not** contain:

- [ ] `SmartEnum.Packaging.dll`
- [ ] `Microsoft.CodeAnalysis*.dll`
- [ ] Core PDB (`lib/net10.0/SmartEnum.pdb`)
- [ ] Any `SmartEnum.Core` package identity / assets

## snupkg validation

- [ ] Exact entries: `SmartEnum.nuspec`, `lib/net10.0/SmartEnum.pdb`, `[Content_Types].xml`
- [ ] Does **not** contain generator PDB, DLLs, icon, or README files
- [ ] nuspec `id` = `SmartEnum`, `version` = `1.0.0-preview.1`
- [ ] `packageType` name is exactly `SymbolsPackage`
- [ ] nuspec does **not** include authors, owners, requireLicenseAcceptance, license, licenseUrl, icon, or readme
- [ ] Core PDB magic is `BSJB` (portable PDB)
- [ ] Packed `lib/net10.0/SmartEnum.dll` CodeView PDB ID matches the snupkg PDB
- [ ] SourceLink / GitHub document URLs present when built from a git checkout with repository metadata

## Test requirements

- [ ] `dotnet test tests/unit/SmartEnum.Tests/SmartEnum.Tests.csproj -c Release`
- [ ] `dotnet test tests/generators/SmartEnum.Generators.Tests/SmartEnum.Generators.Tests.csproj -c Release`
- [ ] `dotnet test tests/integration/SmartEnum.Generator.IntegrationTests/SmartEnum.Generator.IntegrationTests.csproj -c Release`
- [ ] `dotnet test tests/integration/SmartEnum.Package.IntegrationTests/SmartEnum.Package.IntegrationTests.csproj -c Release`
  (includes R3 consumer restore isolation and package archive layout asserts)

## Publish workflow (implemented)

The in-repo workflow [`.github/workflows/publish-nuget.yml`](../../.github/workflows/publish-nuget.yml) performs:

1. **validate** — build, tests, pack, package layout checks, SHA-256 checksums, upload exact artifact set (`nupkg`, `snupkg`, `SHA256SUMS.txt`).
2. **publish** — Environment `nuget-production`; OIDC (`id-token: write`); download + re-verify exact artifact set and checksums; push `.nupkg` with `--no-symbols`, then push `.snupkg` separately; `--skip-duplicate` is forbidden.
3. **github-release** — runs only after **both** pushes succeed (`needs: publish`); attaches the same verified `.nupkg` and `.snupkg`.

Tagged commit must be an ancestor of `origin/main`. Tag name must be exactly `v1.0.0-preview.1` and must match Packaging `Version` `1.0.0-preview.1`.

Default CI (`.github/workflows/ci.yml`) may pack and upload build artifacts for review; that path does **not** publish to NuGet.org.

Partial nupkg/snupkg failure recovery: [partial-nuget-publish-runbook.md](partial-nuget-publish-runbook.md).
Pushes are **not** transactional; there is **no** automatic rollback.

## Authentication and Trusted Publishing (configured)

Authentication method is **decided**: NuGet Trusted Publishing via GitHub Actions OIDC.
A long-lived NuGet API key is **not** stored in the repository.

| Field | Value |
| --- | --- |
| Policy name | `SmartEnumPolicy` |
| Package scope | `SmartEnum` |
| Provider | GitHub Actions |
| Repository | `fdeniz07/SmartEnum` |
| Workflow filename | `publish-nuget.yml` |
| GitHub Environment | `nuget-production` |
| Environment secret | `NUGET_USER` — NuGet.org **profile username** (not email, not an API key) |
| Login action | `NuGet/login` (OIDC → temporary API key for the publish job only) |

Checklist before authorizing a tag / publish attempt:

- [ ] Environment `nuget-production` protections and reviewers are as intended
- [ ] `NUGET_USER` is set on `nuget-production` to the correct NuGet.org profile username
- [ ] Trusted Publishing policy `SmartEnumPolicy` still matches owner/repo/`publish-nuget.yml`/`nuget-production` / package `SmartEnum`
- [ ] No long-lived NuGet API key has been introduced into repository secrets or files

## NuGet.org pre-check (before authorizing public publish)

Historical note: for this preview, Product Owner authorization was required before creating tag `v1.0.0-preview.1` and initiating publication.

- [ ] Package id / version conflict check on NuGet.org for `SmartEnum` / `1.0.0-preview.1`
- [ ] Metadata and README review for public consumers
- [ ] Icon and license expression review
- [ ] Symbol package pairing (`.nupkg` + `.snupkg`) confirmed on the validated artifacts
- [ ] Plan for post-publish SourceLink navigation smoke-test in an IDE against the published symbol package
- [ ] Operators have read [partial-nuget-publish-runbook.md](partial-nuget-publish-runbook.md) (partial-failure / no `--skip-duplicate` behavior)

## Publication status for this preview

**`SmartEnum` `1.0.0-preview.1` is published to NuGet.org:** [package page](https://www.nuget.org/packages/SmartEnum/1.0.0-preview.1).

Publish evidence for this preview:

- Tag: `v1.0.0-preview.1`
- Workflow run: `46218983224` (attempt 2), successful validate/publish/release jobs
- GitHub Release: [v1.0.0-preview.1](https://github.com/fdeniz07/SmartEnum/releases/tag/v1.0.0-preview.1)
- SourceLink IDE navigation and symbol loading verified after publication

Native AOT / trimming validation was **out of scope for this NuGet publication** and does not change the preview package identity or version. Scoped `linux-x64` empirical validation was completed later as roadmap milestone M2.11 (see [ROADMAP.md](../../ROADMAP.md), [MANIFEST.md](../../MANIFEST.md) §6). That validation does **not** claim universal AOT/trim compatibility and does **not** republish this package.
