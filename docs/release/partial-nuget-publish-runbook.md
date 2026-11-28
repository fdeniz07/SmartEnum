# Partial NuGet publication runbook

Operational guidance for the first preview publish of **`SmartEnum` `1.0.0-preview.1`** via [`.github/workflows/publish-nuget.yml`](../../.github/workflows/publish-nuget.yml).

This document does **not** claim the package is published. It does **not** provide automatic rollback. NuGet.org package + symbols pushes are **not transactional**.

Related: [nuget-preview-checklist.md](nuget-preview-checklist.md), [versioning-and-support.md](versioning-and-support.md).

## Exact two-command publish behavior

The publish job runs **two sequential** `dotnet nuget push` commands against the same verified artifact directory:

1. **nupkg only:**
   `dotnet nuget push SmartEnum.1.0.0-preview.1.nupkg … --no-symbols`
   `--no-symbols` is required. Without it, the CLI would also push a sibling `.snupkg` in the same folder, which would defeat the separate second command and can make a later snupkg push fail as a duplicate while the job still looks “partial.”
2. **snupkg only:**
   `dotnet nuget push SmartEnum.1.0.0-preview.1.snupkg …`
   (no `--skip-duplicate`)

Both commands use the same short-lived OIDC temporary API key for that job attempt. The job uses `set -euo pipefail` (fail-closed). `--skip-duplicate` is forbidden.

GitHub Release (`needs: publish`) runs **only** if **both** commands succeed. If command 1 succeeds and command 2 fails:

- The primary package may already exist on NuGet.org.
- Symbols may be missing.
- The GitHub Release job will **not** run.
- There is **no** automatic unlist or rollback.

Treat this as an incident until both artifacts are verified present (or the package is deliberately unpublished/unlisted by the maintainer).

## Inspect NuGet.org state

Package existence and symbol-package availability are **separate** checks. A listed nupkg does **not** prove symbols exist.

1. Open the package page:
   https://www.nuget.org/packages/SmartEnum/1.0.0-preview.1
   (404 means the nupkg is not listed yet or not published.)
2. Confirm version `1.0.0-preview.1` is listed for id `SmartEnum` (nupkg / package identity).
3. Separately check whether **symbols** are available for that version (NuGet.org UI / symbol package presence). Indexing can lag briefly after a successful snupkg push.
4. Keep the failed workflow run URL and logs (without pasting API keys).

Optional network checks (package **existence** only — not symbol availability):

```powershell
# Supported CLI: lists matching packages on the feed (existence / discoverability).
dotnet package search SmartEnum --source https://api.nuget.org/v3/index.json --exact-match

# Or query the NuGet.org registration / flat-container HTTP APIs for id+version presence.
# Example registration leaf (HTTP GET; 404 => version not registered):
# https://api.nuget.org/v3/registration5-gz-semver2/smartenum/1.0.0-preview.1.json
```

Do **not** treat `dotnet package search` (or registration JSON) as proof that symbols are published. Confirm symbols via NuGet.org UI / symbol endpoints after the snupkg step.

Do not paste temporary API keys into tickets or chat.

## Duplicate-version behavior

The workflow **forbids** `--skip-duplicate`.

- Pushing the same `SmartEnum` `1.0.0-preview.1` nupkg again **must fail**.
- Blindly re-running the full workflow after a successful nupkg push will typically fail at the nupkg step and will **not** safely “finish” a missing snupkg by itself if the nupkg push is attempted first again.

Plan retries around the **missing** artifact only.

## Safely retry only the missing symbol package

Only after confirming:

- nupkg `1.0.0-preview.1` is on NuGet.org, and
- snupkg is absent / failed, and
- you still have the **exact** validated artifacts from the failed run (or can reproduce identical bits via the validated artifact download from that run),

then push **only** the snupkg using Trusted Publishing / a short-lived key obtained the same OIDC way (or an equivalent maintainer-controlled secure process). Do **not** introduce a long-lived API key into the repository.

Do not rebuild packages in an ad-hoc publish job without repeating the same validation/checksum gates used by the workflow.

If the snupkg content would differ from the nupkg’s Core PDB identity, stop and escalate; mismatched symbols are worse than missing symbols.

## When unlisting may be considered

Unlisting (or other NuGet.org ownership actions) may be considered only if:

- The published nupkg is wrong or unsafe, or
- The maintainer decides the partial preview must not remain consumable,

and after reviewing NuGet.org owner tools / policies.

Unlisting is **not** automatic rollback. It does not delete the version identity for republish rules. A failed preview may still block re-push of the same version.

Prefer fixing symbols in place when the nupkg bits are correct.

## Verify both artifacts before GitHub Release

The workflow creates the GitHub Release **only after** the publish job succeeds (both pushes).

If you recover from a partial failure manually:

1. Verify nupkg on NuGet.org.
2. Verify snupkg / symbols for the same version (separate from package listing).
3. Only then create the GitHub Release for tag `v1.0.0-preview.1`, attaching the **same** checksum-verified artifacts.

Do not create a “successful” GitHub Release that claims NuGet publication while symbols are missing, unless the Product Owner explicitly accepts a symbols-less preview (default policy: both required).

## Why blindly re-running the full workflow is unsafe

- The nupkg may already be published; a full re-run hits hard duplicate failure.
- A re-run rebuilds/re-uploads new CI artifacts that might not match the already-published nupkg bits.
- Environment approval + OIDC temp keys are one-shot per job attempt; retries need a deliberate plan.
- Concurrent runs are serialized by concurrency group, but human re-runs can still create confusing partial states.

Prefer: inspect → confirm NuGet.org state → retry **only** the missing step with identical verified artifacts → then release.

## Related workflow guarantees (unchanged by this runbook)

- Exact tag `v1.0.0-preview.1`
- Tagged commit must be on protected `main` history
- SHA-256 checksums between validate → publish → release
- No long-lived NuGet API key in the repository
- No `--skip-duplicate`
- nupkg push uses `--no-symbols`; snupkg is a separate second push
- OIDC / `id-token: write` only on the publish job
- Environment `nuget-production` required for publish
