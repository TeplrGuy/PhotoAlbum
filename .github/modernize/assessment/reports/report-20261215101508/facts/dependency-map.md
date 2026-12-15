# Dependency Map

PhotoAlbum declares 3 application package dependencies and 6 test-scope package dependencies across its two .NET 9 projects. The ASP.NET Core web framework is supplied through the Web SDK rather than a direct package reference.

## Dependencies

```mermaid
flowchart LR
    App["PhotoAlbum"]

    subgraph DB["Database and ORM"]
        EFSql["Microsoft.EntityFrameworkCore.SqlServer 9.0.9"]
        EFDesign["Microsoft.EntityFrameworkCore.Design 9.0.9"]
    end
    subgraph Util["Utilities"]
        ImageSharp["SixLabors.ImageSharp 3.1.11"]
    end

    App -->|"persistence"| DB
    App -->|"image processing"| Util
```

### Dependency Summary

| Category | Count | Key Libraries | Notes |
|---|---:|---|---|
| Database and ORM | 2 | Microsoft.EntityFrameworkCore.SqlServer 9.0.9; Microsoft.EntityFrameworkCore.Design 9.0.9 | EF Core provider and design-time tooling; the design package is private to the application project |
| Utilities | 1 | SixLabors.ImageSharp 3.1.11 | Image identification and metadata extraction |

### Version & Compatibility Risks

All directly declared application package versions target the .NET 9 application. No end-of-life package is evident from the project declarations alone. EF Core packages should remain aligned with the application's target framework and with each other during upgrades. The repository has no central package-management file or committed package lock file, so package versions are declared per project and transitive resolution is not pinned in the inspected build files.

### Notable Observations

- The ASP.NET Core Web SDK provides the application's web framework; it is not separately declared as a package.
- EF Core SQL Server and EF Core design-time tooling are both at 9.0.9; the design package uses private assets.
- Package references do not include a direct logging or security library; the application uses ASP.NET Core framework functionality for those concerns.

## Test Dependencies

| Framework | Version | Notes |
|---|---|---|
| coverlet.collector | 6.0.2 | Code coverage collector |
| Microsoft.AspNetCore.Mvc.Testing | 9.0.9 | ASP.NET Core integration-test host |
| Microsoft.EntityFrameworkCore.InMemory | 9.0.9 | In-memory EF Core provider for tests |
| Microsoft.NET.Test.Sdk | 17.12.0 | .NET test execution infrastructure |
| xunit | 2.9.2 | Test framework |
| xunit.runner.visualstudio | 2.8.2 | Visual Studio test adapter |

Total test-scope dependencies: 6

The test project uses xUnit and the ASP.NET Core test host, with an in-memory EF Core provider. No additional contract-testing dependency is declared.
