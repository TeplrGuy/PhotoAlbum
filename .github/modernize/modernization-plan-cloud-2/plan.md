# Modernization Plan: modernization-plan-cloud-2

**Project**: PhotoAlbum
**Status**: Proposal only; owner review and separate execution approval required.

## Technical Framework

- **Language and framework**: C#, ASP.NET Core Razor Pages, .NET 9.
- **Build**: SDK-style projects, MSBuild and the .NET CLI.
- **Database**: EF Core SQL Server; local configuration uses SQL Server LocalDB.
- **Storage**: Local upload files; Azure Blob settings exist in the Bicep template
  but the application does not currently use them.
- **Dependencies**: EF Core, ImageSharp; xUnit and EF Core InMemory for tests.
- **Scope**: `PhotoAlbum.sln` contains the application and test projects. The
  repository search found no other C# projects.

## Overview

Evaluate an upgrade from out-of-support .NET 9 to .NET 10 LTS and address
verified dependency vulnerabilities while preserving photo upload, retrieval,
deletion, authentication, and existing data and external behavior. Azure
Container Apps, Azure SQL and Blob Storage appear in existing infrastructure;
they are candidate hosting and service choices, not authorization to migrate,
provision, or deploy. A separate owner decision is needed before adding those
changes. Detailed tasks and dependencies are in `.metadata/tasks.json`.

## Migration Impact Summary

| Application | Original service | Candidate Azure service | Authentication |
|---|---|---|---|
| PhotoAlbum | Local files | Blob Storage, pending approval | To be decided |
| PhotoAlbum | LocalDB / SQL Server | Azure SQL, pending approval | To be verified |
| PhotoAlbum | Local/container host | Container Apps, pending approval | To be verified |

No Azure service migration, infrastructure generation, or deployment task is
authorized by this plan. Retain the current architecture and data platform
unless the owner separately approves a broader strategy.

## .NET compatibility evidence

The candidate SDK is **10.0.404**, present locally according to
`dotnet --list-sdks`; selection does not establish build or hosting support.
Both projects need API and direct/transitive package compatibility checks.

| Project | Current TFM | Proposed TFM | Selected SDK | API/package findings | Evidence status |
|---|---|---|---|---|---|
| `PhotoAlbum/PhotoAlbum.csproj` | net9.0 | net10.0 candidate | 10.0.404 candidate | EF Core and ImageSharp compatibility unverified | Project inspected; compatibility scan not run |
| `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` | net9.0 | net10.0 candidate | 10.0.404 candidate | xUnit, test SDK and EF InMemory compatibility unverified | Project inspected; compatibility scan not run |

No .NET API compatibility or NuGet advisory audit has been completed for this
plan. The assessment's cloud-readiness findings cannot establish API
compatibility or complete vulnerability coverage. Verify SDK, OS/CPU,
workloads, package APIs, container base images and hosting support before
approval or any retargeting. The existing Dockerfile uses .NET 9 images; the
actual target platform and resource configuration have not been verified.

The supplied task schema has conflicting `additionalProperties: false`
constraints in its base and task-specific `allOf` branches: each rejects
properties required by the other. The task list is well-formed JSON but cannot
pass that schema until the schema is corrected. This is a tooling gap, not a
successful schema validation.

## Assessment evidence and gaps

Source: `.github/modernize/assessment/reports/report-20261215101508/report.md`
and its `facts/assessment-overview.md`. The assessment is a C#/.NET
cloud-readiness analysis; build-dependent coverage was **incomplete** because
MSBuild was unavailable to the analyzer. SQL readiness and sizing were
**unavailable** without Windows access to the SQL server. No independent API,
NuGet vulnerability, performance, or live-hosting scan was performed for this
plan; none should be interpreted as clean. The assessment's AI-generated
security findings require independent verification.

| Domain | Severity in assessment | Evidence and decision |
|---|---|---|
| File IO | Potential | `PhotoService` and `PhotoFile` use local files; candidate Blob migration requires owner approval. |
| Runtime/API | Unassessed | Projects target net9.0; compatibility with net10.0 is not established. |
| Dependencies | Mandatory/optional | Six ImageSharp CVE claims require an independent NuGet advisory audit, including applicability and severity. |
| Database/configuration | Potential | LocalDB connection and local settings exist; target SQL provider behavior and configuration must be tested. |
| Authentication | Mandatory claim | `Web.config` uses `Trusted_Connection`; a Windows authentication mode setting was not found there. Do not treat the claim as verified. |
| Security/code | Potential/optional | Review reported synchronization, logging, XSS and credential findings; `upload.js` uses `innerHTML`, but exploitability is unverified. The Bicep SQL password uses a literal template with a generated suffix, not a fully fixed password. |
| Hosting/operations | Unassessed | Startup applies migrations outside the test environment; multi-replica and rollout behavior need verification. |

The assessment's Security domain is AI-generated, not evidence of completed
.NET CVE coverage. Preserve package-to-advisory and severity evidence from an
independent NuGet audit; treat findings as open until patched and the same audit
is rerun. Exceptions require owner-approved rationale, scope and review date.

## Execution order and acceptance

After review and explicit approval, first complete the runtime upgrade task,
then the dependency security task. Each change must preserve contracts and data,
build and run the relevant suite. Capture before/after commands and test counts,
including failed or skipped tests. Minimum commands are `dotnet build
PhotoAlbum.sln` and `dotnet test PhotoAlbum.Tests/PhotoAlbum.Tests.csproj`.
Record the independent direct and transitive NuGet audit command, package,
advisory, severity, and rerun result; do not suppress advisories to pass.

Meaningful before/after tests must cover affected photo and authentication
behavior. EF InMemory tests do not prove SQL queries, migrations or
transactions: use an isolated nonproduction SQL Server instance for such
claims, or explicitly leave them unverified. For reliability claims verify
startup, health, error handling and telemetry in a test environment without
logging credentials, connection strings or personal data. Performance testing
requires an explicitly authorized nonproduction target, representative load,
response-time/error-rate thresholds and resource/cost guardrails.

## Risks and rollback

- Runtime, packages or hosting may be incompatible: stop and obtain owner
  direction rather than silently expanding scope.
- Dependency upgrades may change behavior: record breaking changes and test
  affected flows; preserve a known-good version for rollback.
- SQL migration or file operations can lose data: back up and rehearse a
  rollback before any approved change; verify restore and existing contracts.
- A successful process exit does not prove a vulnerability audit is clean.
  Keep unresolved findings and unavailable checks visible as open debt.

## Open Questions & Questionnaire

- [ ] Does the owner approve the .NET 10 upgrade and subsequent execution?
- [ ] Is replatforming, Blob Storage migration, or deployment in scope later?
- [ ] Which hosting target, identity model, and isolated SQL test environment
  will the owner authorize?
