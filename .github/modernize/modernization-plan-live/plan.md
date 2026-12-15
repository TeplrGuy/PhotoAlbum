# Modernization Plan: PhotoAlbum .NET 10

**Project**: PhotoAlbum

## Technical Framework

- **Language and framework**: C#, ASP.NET Core Razor Pages, .NET 9
- **Build tool**: .NET SDK/MSBuild; no `global.json` is present
- **Data**: SQL Server provider for photo metadata; Azure Blob Storage for files
- **Key dependencies**: EF Core 9.0.9, Azure SDK, ImageSharp 4.1.2, xUnit
- **Hosting**: Azure Container Apps is configured; Dockerfile uses .NET 9 images

## Overview

Propose upgrading the application and its tests to .NET 10 while preserving
photo workflows, security, configuration, data, and the existing hosting model.
Review and approve this plan before any implementation. This plan does not
authorize deployment, infrastructure changes, or a storage or hosting migration.
No Java build files or projects were found; no Java upgrade is proposed.

## Migration Impact Summary

| Application | Original service | Target | Authentication |
|---|---|---|---|
| PhotoAlbum | .NET 9 / Container Apps | .NET 10 / same host | Preserve |
| PhotoAlbum | SQL Server / Blob Storage | Same data services | Preserve |

## .NET compatibility evidence

Inventory: `dotnet sln PhotoAlbum.sln list` and a repository search for .NET
project files found the following two projects; no `packages.config` was found.
Proposed SDK: **10.0.404**. It is installed and selectable on this Ubuntu 24.04
`linux-x64` planning machine, but without a repository SDK pin the current
default is 11.0.100. No .NET 10 workloads were listed as installed.

| Project | Current TFM | Proposed TFM | Selected SDK | API/package findings | Evidence status |
|---|---|---|---|---|---|
| `PhotoAlbum/PhotoAlbum.csproj` | net9.0 | net10.0 | 10.0.404 | EF Core SQL Server 9.0.9 and ImageSharp 4.1.2 require target compatibility review; transitive advisories below | Inventory and NuGet audit completed; target API/package compatibility unassessed; build blocked |
| `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` | net9.0 | net10.0 | 10.0.404 | EF InMemory and MVC Testing 9.0.9 require target compatibility review; same transitive advisories | Inventory and NuGet audit completed; target API/package compatibility unassessed; tests blocked |

### Findings and evidence status

| Domain / severity | Evidence and status |
|---|---|
| Runtime, SDK / medium | `dotnet --info`, `dotnet workload list`, and an isolated SDK selection confirmed .NET 10.0.404 on Linux x64; destination OS/CPU and required workloads remain to be verified. |
| API and target packages / unknown | No .NET 10 compatibility scanner was run; target API and package compatibility are not established. The NuGet advisory audit below covers .NET/NuGet dependencies, not API compatibility or other languages. |
| Dependencies / high | `dotnet list PhotoAlbum.sln package --include-transitive --vulnerable` completed for both net9.0 projects, using nuget.org. Each resolves `Microsoft.Bcl.Cryptography` 10.0.2 (GHSA-jhxf-6qff-p2jg) and `System.Text.Json` 10.0.9 (GHSA-jhxf-6qff-p2jg and GHSA-mr7c-36pq-2g89), all reported high severity. Findings remain open even though the command exited successfully. |
| Build and tests / high | `dotnet build PhotoAlbum.sln --configuration Release --nologo` and `dotnet test PhotoAlbum.Tests/PhotoAlbum.Tests.csproj --configuration Release --nologo` both failed before tests because ImageSharp 4.1.2 requires a license. Test count: 0 executed; no passing baseline is claimed. Both commands used the default SDK 11.0.100. |
| Configuration and hosting / unknown | `PhotoAlbum/Program.cs`, `Dockerfile`, and `azure.yaml` establish current configuration and host intent; .NET 10 image, Container Apps support, startup and identity compatibility are unverified. |
| Database and behavior / unknown | SQL Server and Blob usage are evidenced in `PhotoAlbum/Program.cs` and `PhotoAlbum/Services/PhotoService.cs`; no live provider, migration, transaction, Blob, or end-to-end checks were run. In-memory tests cannot prove SQL Server behavior. |
| Security coverage / unknown | NuGet audit covers known package advisories, not application code or every security domain. Modernize CLI security coverage for .NET was not established; no clean security conclusion is claimed. |

The existing cloud-readiness assessment may be stale; current project files
and code take precedence. No performance or reliability claims are made.

The generated task JSON parses and its dependencies are ordered, but validation
against the supplied task schema fails: its `allOf` branches each forbid the
other branch's required properties. The schema also omits `skills` for upgrade
and security tasks despite the planning guidelines requiring them. Correct the
schema and revalidate before consuming the task list for execution.

## Ordered work and acceptance

The internal task list contains the ordered upgrade and subsequent security
remediation. The upgrade must first establish an approved, usable license and
capture behavior before changes. After approval, both projects must target
`net10.0`, build with the selected .NET 10 SDK, and pass their relevant tests.
Record exact commands and counts before and after the change; exercise upload,
retrieval, deletion, authorization, error handling and startup end to end.
Validate SQL Server-specific queries, migrations and transactions on an
isolated nonproduction SQL Server, or explicitly report the provider gap.
Verify host/image, configuration, identity, health and telemetry in an
authorized test environment before claiming compatibility or reliability.

Audit direct and transitive NuGet dependencies again after remediation; retain
package, advisory and severity evidence. Findings remain open until the same
audit is rerun and confirms remediation. Do not suppress advisories; exceptions
require an owner-approved rationale, scope and review date. Performance testing
requires explicit approval, a representative nonproduction workload, response
time and error-rate thresholds, and resource/cost guardrails. Never log
credentials, connection strings or personal data.

## Risks and rollback

- The missing ImageSharp license blocks a build and test baseline; resolve it
  through an authorized license or approved alternative before implementation.
- API, NuGet, container image, identity and hosting compatibility are
  unverified. Check them before retargeting and preserve external contracts.
- Startup applies database migrations. Back up data and rehearse rollback on an
  isolated SQL Server; do not assume an application rollback reverses schema.
- For an approved release, retain the previous deployable image and restore
  the prior application version and compatible database backup if needed.
  Any actual deployment or resource change needs separate owner approval.
