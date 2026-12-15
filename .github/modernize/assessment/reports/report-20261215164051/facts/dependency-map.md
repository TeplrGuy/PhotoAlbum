# Dependency Map

PhotoAlbum declares three external production dependencies and six test-scope dependencies across its application and test projects.

## Dependencies

```mermaid
flowchart LR
    App["PhotoAlbum"]

    subgraph DB["Database / ORM"]
        EFDesign["Entity Framework Core Design 9.0.9"]
        EFSql["Entity Framework Core SQL Server 9.0.9"]
    end

    subgraph Util["Utilities"]
        ImageSharp["SixLabors.ImageSharp 3.1.11"]
    end

    App -->|"EF tooling"| DB
    App -->|"image processing"| Util
```

### Dependency Summary

| Category | Count | Key Libraries | Notes |
|---|---:|---|---|
| Database / ORM | 2 | Microsoft.EntityFrameworkCore.Design 9.0.9, Microsoft.EntityFrameworkCore.SqlServer 9.0.9 | EF Core provider and design tooling for SQL Server |
| Utilities | 1 | SixLabors.ImageSharp 3.1.11 | Image format detection and dimension extraction |

### Version & Compatibility Risks

The application targets .NET 9 and declares Entity Framework Core 9.0.9 packages consistently. ImageSharp 3.1.11 is a separate image-processing dependency. No legacy framework, central package management, lock file, or BOM import was detected in the project manifests.

### Notable Observations

- EF Core Design is marked with private assets and build/native/transitive includes, so it is tooling-oriented rather than an application runtime dependency.
- SQL Server is the only database integration; it is configured for LocalDB in the default application settings.
- SixLabors.ImageSharp is the only third-party image-processing dependency and is used to validate and inspect uploads.

## Test Dependencies

| Framework | Version | Notes |
|---|---:|---|
| coverlet.collector | 6.0.2 | Code coverage collector |
| Microsoft.AspNetCore.Mvc.Testing | 9.0.9 | ASP.NET Core integration testing support |
| Microsoft.EntityFrameworkCore.InMemory | 9.0.9 | In-memory EF Core database for unit tests |
| Microsoft.NET.Test.Sdk | 17.12.0 | Test platform SDK |
| xUnit | 2.9.2 | Primary unit test framework |
| xUnit runner for Visual Studio | 2.8.2 | Executes xUnit tests in the test platform |

Total test-scope dependencies: 6

The test project uses xUnit with the Microsoft test SDK and in-memory EF Core. Integration testing support is also declared, but the inspected test suite contains service-level unit tests.
