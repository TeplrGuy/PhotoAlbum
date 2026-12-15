# Dependency Map

PhotoAlbum is an ASP.NET Core 9.0 Razor Pages application with 3 declared external (non-test) dependencies and 5 test-scoped dependencies across its two projects.

## Dependencies

```mermaid
flowchart LR
    App["PhotoAlbum (ASP.NET Core 9.0)"]

    subgraph DB["Database / ORM"]
        EFDesign["EF Core Design 9.0.9"]
        EFSqlServer["EF Core SqlServer 9.0.9"]
    end
    subgraph Util["Utilities"]
        ImageSharp["SixLabors.ImageSharp 3.1.11"]
    end

    App -->|"persistence"| DB
    App -->|"image processing"| Util
    EFDesign -.->|"tooling for"| EFSqlServer
```

### Dependency Summary

| Category | Count | Key Libraries | Notes |
|----------|-------|----------------|-------|
| Database / ORM | 2 | Microsoft.EntityFrameworkCore.SqlServer 9.0.9, Microsoft.EntityFrameworkCore.Design 9.0.9 | Targets SQL Server LocalDB; `.Design` is a dev-time/tooling package (migrations) with `PrivateAssets=all`, not a runtime dependency |
| Utilities | 1 | SixLabors.ImageSharp 3.1.11 | Used for image dimension extraction/processing during photo upload |

No dedicated Web Framework, Messaging, Caching, Logging, Security, or Observability packages are declared — these capabilities rely on the built-in ASP.NET Core 9.0 framework (Razor Pages, Kestrel, default logging) rather than separate NuGet packages.

### Version & Compatibility Risks

All production dependencies are current and aligned with .NET 9.0 (actively supported, non-LTS release with support until ~May 2026). EF Core 9.0.9 and SixLabors.ImageSharp 3.1.11 are both recent stable releases with no known end-of-life concerns. The main forward-looking risk is .NET 9's STS (Standard Term Support) lifecycle — the app will need to move to .NET 10 (LTS) or a later release within the support window to avoid running an unsupported runtime. No deprecated or abandoned packages were found.

### Notable Observations

- The dependency footprint is intentionally minimal — only persistence (EF Core) and image processing (ImageSharp) are externalized, with everything else (routing, DI, logging, security) handled by the built-in ASP.NET Core framework.
- No Azure SDK packages (e.g., Azure.Storage.Blobs) are present yet, consistent with the project's stated goal of migrating from local file storage (`wwwroot/uploads`) to Azure Blob Storage — this will be a net-new dependency to add during modernization.
- `Microsoft.EntityFrameworkCore.Design` is correctly scoped as a build-time-only tool (`PrivateAssets=all`) and does not ship with the runtime app, reducing deployment footprint.
- No dedicated logging, security, or observability libraries (e.g., Serilog, Application Insights, Microsoft.Identity) are declared, which may be a gap to address for production readiness and cloud migration (e.g., adding Application Insights for Azure telemetry).

## Test Dependencies

| Framework | Version | Notes |
|-----------|---------|-------|
| xunit | 2.9.2 | Primary test framework |
| xunit.runner.visualstudio | 2.8.2 | Test discovery/runner integration for VS/CLI |
| Microsoft.NET.Test.Sdk | 17.12.0 | .NET test SDK host |
| Microsoft.AspNetCore.Mvc.Testing | 9.0.9 | Integration testing via `WebApplicationFactory` |
| Microsoft.EntityFrameworkCore.InMemory | 9.0.9 | In-memory EF Core provider for test isolation |
| coverlet.collector | 6.0.2 | Code coverage collection |

Total test-scope dependencies: 6

The test stack is current and well-suited for integration testing of Razor Pages (via `Mvc.Testing`) with an in-memory EF Core provider to avoid requiring LocalDB in CI. No contract-testing or load-testing libraries are present, which is reasonable given the application's small, single-service scope.
