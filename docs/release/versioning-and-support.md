# Versioning and support

This document defines version numbering and support expectations for SmartEnum.

Operational packaging and publish preparation steps for the current preview remain in [nuget-preview-checklist.md](nuget-preview-checklist.md). That checklist does not replace this policy.

## Semantic Versioning

SmartEnum uses [Semantic Versioning](https://semver.org/) (`MAJOR.MINOR.PATCH`), optionally with a prerelease label (`MAJOR.MINOR.PATCH-prerelease`).

Examples:

- `1.0.0-preview.1` — prerelease
- `1.0.0` — first stable release (when published)
- `1.1.0` — compatible additive changes after a stable release
- `2.0.0` — breaking changes after a stable release

## Preview releases

While the package version includes a prerelease label such as `preview`:

- Public APIs are **not yet stabilized**.
- Breaking changes are allowed when needed to reach a coherent 1.0 surface.
- Intentional breaking changes should still be called out in the Pull Request and release notes when a new preview is cut.
- Consumers should pin exact preview versions and expect churn.

The current preview identifier targeted by this repository’s packaging work is `1.0.0-preview.1`, published on NuGet.org: [SmartEnum 1.0.0-preview.1](https://www.nuget.org/packages/SmartEnum/1.0.0-preview.1).

Scoped Native AOT / trimming validation for documented .NET 10 `linux-x64` Release consumer scenarios (roadmap M2.11) does **not** change the package version, does **not** create a stable API guarantee, and does **not** by itself authorize a new NuGet publication. Unvalidated RIDs and platforms remain outside the support commitment of this preview.

## Stable releases

After the first stable `1.0.0` (or later stable line):

- **MINOR** versions should remain backward compatible for the documented public API (additive changes).
- **MAJOR** versions may introduce breaking changes.
- Patch releases should focus on fixes without breaking the public API.

Until a stable release exists, there is **no** stable compatibility commitment.

## Supported versions and security

Security-supported versions are listed in [SECURITY.md](../../SECURITY.md).

Summary:

- `1.0.0-preview.1` — security fixes at maintainer discretion
- Other previews and unpublished local builds — best effort only
- Stable lines — only after they exist and `SECURITY.md` is updated

## No LTS commitment

SmartEnum does **not** offer a long-term support (LTS) promise. Support scope is whatever `SECURITY.md` and this document currently state.
