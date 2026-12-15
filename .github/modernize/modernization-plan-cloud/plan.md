# Modernization Plan: modernization-plan-cloud

**Project**: PhotoAlbum  
**Status**: Proposal only; owner review and separate execution approval required.

## Technical Framework

- **Language and framework**: C#, ASP.NET Core Razor Pages on .NET 9.
- **Build**: MSBuild / .NET SDK; solution `PhotoAlbum.sln`.
- **Data**: EF Core SQL Server with LocalDB configuration; photos on local disk.
- **Key dependencies**: EF Core 9.0.9 and SixLabors.ImageSharp 3.1.11.
- **Hosting**: Existing Dockerfile and Bicep describe Azure Container Apps;
  actual deployed resources and compatibility are not verified.

## Overview

Propose upgrading the application and tests to .NET 10 LTS, migrating photo
storage to Azure Blob Storage, and preparing SQL and configuration for Azure.
Preserve gallery, upload, download, delete, login and metadata behavior. Existing
infrastructure is evidence of intended targets, not proof of deployment or an
authorization to change it. Hosting changes, provisioning and deployment are
outside this plan.

## Migration Impact Summary

| Application | Original Service | New Azure Service | Authentication | Comments |
|---|---|---|---|---|
| PhotoAlbum | Local uploads | Blob Storage | Managed identity | Preserve photos |
| PhotoAlbum | LocalDB / SQL Server | Azure SQL Database | Managed identity | Preserve data |
| PhotoAlbum | Local secret settings | Key Vault candidate | Managed identity | Review secrets |
| PhotoAlbum | Container hosting | Container Apps candidate | Existing design | No deployment |

## .NET compatibility evidence

Complete solution inventory: `dotnet sln PhotoAlbum.sln list` returned the two
projects below; both use SDK-style project files. Candidate SDK 10.0.404 is
installed on this Linux x64 planning host; absent a `global.json`, the currently
selected SDK is 11.0.100. Selection of SDK 10 for execution requires an explicit
compatibility check, including OS/CPU, workloads and Azure hosting support.

| Project | Current TFM | Proposed TFM | Selected SDK | API/package compatibility findings | Evidence status |
|---|---|---|---|---|---|
| `PhotoAlbum/PhotoAlbum.csproj` | net9.0 | net10.0 candidate | 10.0.404 candidate | EF Core 9.0.9 and ImageSharp 3.1.11 require target compatibility review; ImageSharp has six NuGet advisories. | Inventory and NuGet audit complete; .NET 10 API, workload and host checks not run. |
| `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` | net9.0 | net10.0 candidate | 10.0.404 candidate | Test SDK, xUnit, ASP.NET test host and EF InMemory compatibility not assessed. | Inventory and NuGet audit complete; .NET 10 API and package checks not run. |

## Evidence and findings

- **Cloud readiness, C#**: The Modernize assessment
  `.github/modernize/assessment/reports/report-20261215102347/report.md`
  completed with findings: local I/O, local configuration, SQL connection and
  authentication flags. `PhotoService`, `PhotoFile` and `Program` use disk;
  Bicep supplies Blob settings that the current service does not consume.
- **Authentication, potential**: The report flags Windows authentication in
  `PhotoAlbum/Web.config`, but that file contains a LocalDB connection and no
  Windows authentication setting. `Login.cshtml.cs` uses configured credentials
  and a default username, not a hardcoded password. Verify the real deployment
  configuration and secret handling before changing authentication behavior.
- **Database and configuration, potential**: `Program.cs` uses EF Core SQL
  Server and applies migrations at startup; `appsettings.json` points to
  LocalDB. Azure SQL provider behavior, data migration, identity permissions,
  configuration and rollback need validation in an isolated environment.
- **Security, high/moderate**: On 2026-12-15,
  `dotnet list PhotoAlbum.sln package --vulnerable --include-transitive --no-restore`
  completed against nuget.org with open findings. ImageSharp 3.1.11 is direct
  in the app and transitive in the tests: high
  [GHSA-v76p-62qx-wwq2](https://github.com/advisories/GHSA-v76p-62qx-wwq2),
  [GHSA-j3p4-wp97-rph4](https://github.com/advisories/GHSA-j3p4-wp97-rph4),
  [GHSA-j9gm-c75j-xc9q](https://github.com/advisories/GHSA-j9gm-c75j-xc9q),
  [GHSA-jjfr-hcj7-qf5w](https://github.com/advisories/GHSA-jjfr-hcj7-qf5w);
  moderate [GHSA-gwg2-r3hj-4w44](https://github.com/advisories/GHSA-gwg2-r3hj-4w44)
  and [GHSA-wmxv-xphr-5c9g](https://github.com/advisories/GHSA-wmxv-xphr-5c9g).
  Findings remain open until remediation and a repeat audit. The assessment's
  AI-generated CVEs and logging finding need independent verification.
- **Coverage limits**: Modernize cloud-readiness reports C# findings; its
  .NET security-domain completion is not established, so it is not evidence
  of complete CVE coverage. NuGet audit covers restored NuGet dependencies,
  not application code, all operating-system dependencies or runtime APIs.
  Target .NET API compatibility, hosting, provider-specific behavior,
  operational telemetry and performance checks were not run; none is a clean
  result. Static asset optimization is optional and not necessary to resolve
  the confirmed storage issue.

## Ordered approach and validation

The internal task list orders the runtime upgrade first, then Blob storage,
Azure SQL readiness, configuration/secrets and security remediation. Each
implementation task depends on its predecessor. Execute only after owner
approval and review of its applicable skill references. No deployment task is
authorized by this planning request.

Before and after every approved change, run meaningful impacted behavior tests,
`dotnet build PhotoAlbum.sln` and
`dotnet test PhotoAlbum.Tests/PhotoAlbum.Tests.csproj`; record exact commands,
test counts and results. The planning baseline test command passed 7 of 7 tests
on 2026-12-15, but uses EF InMemory and local temporary storage. It does not
prove SQL queries, migrations or transactions. Exercise upload, retrieval and
deletion end to end using an isolated nonproduction Azure Blob and SQL provider,
including failure recovery and preservation of existing photo references; if
unavailable, explicitly report the gap. Verify startup, health, error handling
and telemetry in that environment, without logging credentials, connection
strings or personal data. Performance claims require an explicitly authorized
nonproduction target, representative load, agreed latency/error thresholds
and resource/cost guardrails; no performance test is authorized here.

## Risks, rollback and acceptance

- Runtime/package incompatibility may block the upgrade: retain the prior build
  and revert the upgrade as a unit after safeguarding data.
- Blob migration may leave missing files or orphaned records: inventory and
  back up existing files, verify copies and consistency, and retain a tested
  cutback path to the original files and metadata.
- SQL migration or startup migrations may alter data: back up and restore-test
  the database, plan migration ownership and rollback before any cutover.
- Identity/configuration changes may deny access or expose secrets: verify
  least-privilege access and rollback settings in nonproduction.
- Acceptance requires owner-approved target compatibility evidence for both
  projects, passing builds and impacted tests with counts, verified end-to-end
  photo and SQL behavior, preserved data and authentication, operational checks,
  and a repeat direct/transitive NuGet audit with findings remediated or
  explicitly owner-approved exceptions with rationale, scope and review date.
  Missing environments or checks remain open gaps.

## Task artifact validation limitation

The supplied `tasks-schema.json` cannot validate any nonempty task: its
`allOf` combines base and subtype schemas that both forbid each other's
required properties. It also omits the upgrade and security `skills` properties
required by the planning guidance. Standard JSON Schema validation therefore
fails for all five tasks. Resolve the schema/tooling conflict before consuming
the task file; the schema reference identifies the skill-supplied schema,
which is removed with the temporary skill context after planning.
