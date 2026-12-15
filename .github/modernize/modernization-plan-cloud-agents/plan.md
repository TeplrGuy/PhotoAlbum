# Modernization Plan: PhotoAlbum cloud readiness

**Project**: PhotoAlbum  
**Status**: Proposal only; owner review and separate execution approval required.

## Technical Framework

- **Language and framework**: C#, ASP.NET Core 9.0, `net9.0`.
- **Build**: MSBuild / .NET SDK; SDK 11.0.100 used for current checks.
- **Database**: EF Core 9.0.9 and SQL Server LocalDB; tests use EF InMemory.
- **Storage**: Local `wwwroot/uploads`; Blob settings exist but are not consumed.
- **Image processing**: SixLabors.ImageSharp 3.1.11.
- **Scope**: `PhotoAlbum.sln`: PhotoAlbum and PhotoAlbum.Tests.

## Overview

Propose an evidence-led runtime upgrade and cloud-readiness refactors, followed
by dependency security remediation. Preserve gallery, upload, download, delete,
authentication, data, and existing external contracts. Azure Blob Storage,
Azure SQL and Azure App Configuration are candidate targets, not deployment
authorization. No infrastructure provisioning or deployment is included.
Confirm the owner's strategy and target decisions before execution.

## Migration Impact Summary

| Application | Original service | Candidate service | Authentication |
|---|---|---|---|
| PhotoAlbum | Local photo files | Azure Blob Storage | Managed identity |
| PhotoAlbum | SQL Server LocalDB | Azure SQL Database | Managed identity |
| PhotoAlbum | Local settings | Azure App Configuration | Managed identity |
| PhotoAlbum | Admin cookie login | Existing login, reviewed | Owner decision |

## .NET compatibility evidence

| Project | Current TFM | Proposed TFM | Candidate SDK | API/package findings | Evidence status |
|---|---|---|---|---|---|
| PhotoAlbum/PhotoAlbum.csproj | net9.0 | net10.0 | 10.0.404 | ImageSharp 3.1.11 has six NuGet advisories; API compatibility not assessed | Current build passed; target compatibility incomplete |
| PhotoAlbum.Tests/PhotoAlbum.Tests.csproj | net9.0 | net10.0 | 10.0.404 | Transitive ImageSharp advisories; test package/API compatibility not assessed | Seven current tests passed; target compatibility incomplete |

The current .NET 9 runtime is out of support; evaluate .NET 10 LTS rather than
assuming compatibility. SDK 10.0.404 is installed on Linux x64; target SDK,
OS/CPU, workloads, API and NuGet compatibility, and hosting support remain to
be verified. Hosting candidate: existing Azure Container Apps configuration,
subject to owner confirmation; test project has no hosting target. Replatform
only, if selected instead, preserves runtime, architecture and SQL platform
where supported; stop for approval if the destination requires broader changes.

## Findings and evidence

- **Cloud readiness (assessment)**: local/network I/O, local application
  configuration, SQL connection, connection strings and static content need
  cloud-compatible handling. `Web.config` contains a LocalDB trusted
  connection, not a Windows-authentication element; `Program.cs` configures
  cookie authentication. Verify deployment relevance before changing auth.
  Login reads its password from configuration; the reported hardcoded login
  secret is not established by the cited code. Review all cited occurrences
  and document false positives, including the legacy configuration-builder
  finding, rather than inventing migrations.
- **Mandatory security (assessment, high)**: CVE-2026-106110,
  CVE-2026-106113, CVE-2026-106115 and CVE-2026-106118 affect the
  referenced ImageSharp version. The report also identifies optional
  CVE-2026-106114 and CVE-2026-106116; retain as open debt until remediated.
- **Independent .NET dependency evidence**: `dotnet list PhotoAlbum.sln
  package --vulnerable --include-transitive` completed against nuget.org on
  2026-12-15. ImageSharp 3.1.11 is direct in PhotoAlbum and transitive in
  PhotoAlbum.Tests. High: GHSA-v76p-62qx-wwq2, GHSA-j3p4-wp97-rph4,
  GHSA-j9gm-c75j-xc9q, GHSA-jjfr-hcj7-qf5w. Moderate:
  GHSA-gwg2-r3hj-4w44, GHSA-wmxv-xphr-5c9g. Both projects use
  PackageReference; no `packages.config` was found. A successful command is
  not a clean audit; all six remain open.
- **Coverage**: the supplied Modernize assessment is a C#/.NET cloud and
  security finding source, not a complete .NET compatibility or CVE audit.
  Its overview reports unavailable MSBuild and SQL readiness assessment.
  Current build and NuGet audit supplement, but do not repair, those gaps.
  Target API compatibility, actual SQL Server migration/query/transaction
  behavior, Azure hosting/configuration, and production workloads are
  unassessed; do not report them as clean.
- **Current validation**: `dotnet build PhotoAlbum.sln --no-restore` passed
  after restore with six advisory warnings. `dotnet test
  PhotoAlbum.Tests/PhotoAlbum.Tests.csproj --no-restore` passed 7, failed 0,
  skipped 0. These tests do not establish SQL Server provider behavior.

## Execution and acceptance

Ordered tasks and dependencies are in `.metadata/tasks.json`: runtime candidate,
storage, configuration and SQL/authentication readiness, then security. Obtain
approval before execution or any expansion to hosting, infrastructure or
deployment. Review applicable skill references before execution.
The bundled `.metadata/tasks-schema.json` corrects conflicting property
constraints in the supplied task schema; validation against the original schema
rejects every task because its `allOf` branches disallow each other's fields.

Each approved change must preserve contracts, build, and run relevant behavior
tests before and after the change, recording exact commands and test counts.
Exercise upload, read, delete, authorization and failure/rollback paths. Use an
isolated nonproduction SQL Server for provider-specific queries, migrations and
transactions; otherwise report that evidence gap. Validate health, startup,
errors and telemetry in a test environment before claiming reliability. Do not
log credentials, connection strings or personal data. Performance claims require
an authorized representative nonproduction target, agreed response-time and
error-rate thresholds and resource/cost guardrails.

Security acceptance requires an independent direct/transitive NuGet audit
before and after remediation, preserved advisory and severity evidence, and no
unresolved findings unless the owner approves an exception with rationale,
scope and review date. Never suppress advisories to pass. Document breaking
changes if a major dependency upgrade is required.

## Risks and rollback

Blob cutover can orphan files or change URL semantics; verify data and restore
the previous storage configuration if validation fails. Preserve database
backups and tested rollback/migration procedures before changing connection or
schema behavior. Dependency and runtime upgrades may break APIs or hosting;
retain the previous build and configuration for rollback. Never perform a
destructive migration or production operation without separate authorization.
