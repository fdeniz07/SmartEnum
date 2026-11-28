# Security Policy

## Reporting a vulnerability

Report security vulnerabilities **privately** using GitHub Private Vulnerability Reporting.

**Preferred link:**

https://github.com/fdeniz07/SmartEnum/security/advisories/new

**Via the UI:** open the repository **Security** tab → **Advisories** / **Report a vulnerability** (wording may vary slightly in the GitHub UI).

**Do not** publish vulnerability details in public Issues, Pull Requests, Discussions, or commit messages.

The maintainer coordinates private advisories. See [MAINTAINERS.md](MAINTAINERS.md). There is no separate security email address for this repository, and there is no promised response-time SLA.

### Private Vulnerability Reporting status

Private Vulnerability Reporting is **enabled** for this repository. Reporters can use the preferred link and Security-tab flow above.

If GitHub repository settings change later, the maintainer is responsible for keeping this policy accurate.

## Supported versions

| Version | Security updates |
| --- | --- |
| `1.0.0-preview.1` | At maintainer discretion |
| Other preview identifiers / unpublished local builds | Best effort only; no support commitment |
| Stable `1.x` (not yet released) | No commitment until a stable release exists and this table is updated |

There is **no** long-term support (LTS) commitment.

Preview packages are not claimed to be published on NuGet.org solely by this policy. Packaging and publication process notes live in [docs/release/nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md). Versioning expectations are described in [docs/release/versioning-and-support.md](docs/release/versioning-and-support.md).

## Security updates

When a fix is prepared, the maintainer may publish a GitHub security advisory and/or a fixed package version according to project release practices. Scope of fixes follows the supported-versions table above.
