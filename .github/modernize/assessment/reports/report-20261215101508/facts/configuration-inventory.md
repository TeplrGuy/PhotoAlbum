# Configuration & Externalized Settings Inventory

The project has file-based defaults, ASP.NET Core environment overrides, and Azure deployment configuration supplied through Bicep and deployment scripts. Application secrets are expected from external configuration or .NET User Secrets; no centralized secret-store reference was found.

## Configuration Sources

| Source | Type | Path/Location | Notes |
|---|---|---|---|
| Application defaults | JSON configuration | `PhotoAlbum/appsettings.json` | Default connection string, upload settings, logging, admin username, and allowed hosts. |
| Development overrides | Environment-specific JSON | `PhotoAlbum/appsettings.Development.json` | Detailed errors and development logging overrides. |
| Local run profiles | ASP.NET Core launch settings | `PhotoAlbum/Properties/launchSettings.json` | `http` and `https` profiles set Development environment and local URLs. |
| IIS configuration | XML | `PhotoAlbum/Web.config` | Contains a duplicate LocalDB connection string; application code uses `IConfiguration` and EF Core, and no direct use of this XML setting was identified. |
| Build/project settings | MSBuild project files | `PhotoAlbum/PhotoAlbum.csproj`, `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj`, `PhotoAlbum.sln` | Target framework, package versions, test project settings, and implicit Debug/Release build configurations. |
| User secrets | .NET Secret Manager identifier | `PhotoAlbum/PhotoAlbum.csproj` | A User Secrets ID is configured for local development; actual user-secret values are not in the repository. |
| Deployment environment template | Environment file example | `.env.example` | Documents `RESOURCE_GROUP`; actual `.env` is ignored by Git. |
| Container build | Dockerfile | `Dockerfile` | Multi-stage .NET 9 image; runtime exposes port 8080. |
| Azure deployment definition | Azure Developer CLI YAML | `azure.yaml` | Selects Bicep infrastructure, Container Apps host, and deployment hooks. |
| Infrastructure configuration | Bicep | `infra/main.bicep` | Defines Azure resources, runtime environment variables, identity assignments, and container sizing. |
| Deployment overrides | Shell scripts | `deploy-to-azure.sh`, `infra/hooks/*.sh` | Reads optional `.env`, derives resource details, and sets Azure Container App environment variables. |
| Runtime environment | Environment variables / ASP.NET Core configuration | Local process or Azure Container App | Environment variables can override JSON configuration; deployment supplies production settings. |

No external configuration repository, config server, Azure App Configuration, Key Vault, AWS Secrets Manager, or HashiCorp Vault integration was found in the application configuration sources.

## Build Profiles

| Profile | Activation | Purpose | Key Dependencies/Plugins |
|---|---|---|---|
| Debug | Default local `dotnet build` configuration; `-c Debug` can select explicitly | Development build | No conditional package references identified. |
| Release | `-c Release`; used by Docker build and publish | Optimized deployment build | No conditional package references identified. |

No custom MSBuild build profiles or conditional compilation symbols were identified. The project targets `net9.0`; no `global.json` SDK pin was found.

## Runtime Profiles

| Profile | Activation Method | Config Files | Key Overrides |
|---|---|---|---|
| Development | `ASPNETCORE_ENVIRONMENT=Development` in both launch profiles | `appsettings.json`, then `appsettings.Development.json` | Detailed errors enabled; more verbose application and EF Core logging. |
| Production | `ASPNETCORE_ENVIRONMENT=Production` set by Azure Bicep and `deploy-to-azure.sh` | `appsettings.json` plus environment variables; no `appsettings.Production.json` found | Azure supplies the SQL connection string; Production enables the non-Development exception/HSTS branch. |
| Other/default | Host environment; no additional profile-specific file found | `appsettings.json` | Base settings apply; environment-specific behavior depends on host configuration. |
| Test mode | `IsTestEnvironment` configuration value, defaulting to `false` when absent | No dedicated test appsettings file found | When true, skips startup database migrations. Unit tests use an in-memory provider and do not start the host. |

Only one ASP.NET Core environment is set at a time by the inspected launch and deployment definitions; no profile-combination mechanism was identified.

## Properties Inventory

### PhotoAlbum

| Property Key | Default | Profiles | Source |
|---|---|---|---|
| `ConnectionStrings:DefaultConnection` | LocalDB database `PhotoAlbumDb`; connection uses trusted connection and MARS | Base configuration; overridden by Azure environment variable `ConnectionStrings__DefaultConnection` in Production | `PhotoAlbum/appsettings.json`; Azure `infra/main.bicep` and `deploy-to-azure.sh`; duplicate in `PhotoAlbum/Web.config` |
| `FileUpload:MaxFileSizeBytes` | `10485760` (10 MiB) | Base; no override found | `PhotoAlbum/appsettings.json` |
| `FileUpload:AllowedMimeTypes` | `image/jpeg`, `image/png`, `image/gif`, `image/webp` | Base; no override found | `PhotoAlbum/appsettings.json` |
| `FileUpload:MaxFilesPerUpload` | `10` | Base; no override found | `PhotoAlbum/appsettings.json`; no use of this property was found in application code |
| `FileUpload:UploadPath` | `wwwroot/uploads` | Base; no override found | `PhotoAlbum/appsettings.json` |
| `Logging:LogLevel:Default` | `Information` | Development overrides to `Debug` | `PhotoAlbum/appsettings.json`, `PhotoAlbum/appsettings.Development.json` |
| `Logging:LogLevel:Microsoft.AspNetCore` | `Warning` | Development overrides to `Information` | `PhotoAlbum/appsettings.json`, `PhotoAlbum/appsettings.Development.json` |
| `Logging:LogLevel:Microsoft.EntityFrameworkCore` | Not set in base | Development sets `Information` | `PhotoAlbum/appsettings.Development.json` |
| `DetailedErrors` | Not set in base (false by framework default) | Development sets `true` | `PhotoAlbum/appsettings.Development.json` |
| `Admin:Username` | `admin` | Base; application code also falls back to `admin` | `PhotoAlbum/appsettings.json`, `PhotoAlbum/Pages/Login.cshtml.cs` |
| `Admin:Password` | Not configured in repository; login fails closed if absent | Expected external setting, such as user secrets or environment variable | `PhotoAlbum/Pages/Login.cshtml.cs`; no checked-in value found |
| `AllowedHosts` | `*` | Base; no override found | `PhotoAlbum/appsettings.json` |
| `IsTestEnvironment` | `false` when absent | Can be set by host/test configuration | `PhotoAlbum/Program.cs`; no checked-in setting found |
| `AzureStorageBlob:Endpoint` | Not set in appsettings | Set by Azure infrastructure/deployment | `infra/main.bicep`, `deploy-to-azure.sh`; no consuming application code was found |
| `AzureStorageBlob:ContainerName` | Not set in appsettings | Azure deployment sets `photos` | `infra/main.bicep`, `deploy-to-azure.sh`; no consuming application code was found |
| `ASPNETCORE_ENVIRONMENT` | Host default when unset | Development for launch profiles; Production in Azure | `PhotoAlbum/Properties/launchSettings.json`, `infra/main.bicep`, `deploy-to-azure.sh` |
| `ASPNETCORE_URLS` | Not explicitly set | No override found | No explicit setting found; Docker exposes port 8080. |

The Docker/Azure environment-variable configuration hierarchy uses double underscores for nested keys (for example, `ConnectionStrings__DefaultConnection`). The Azure SQL connection string is configured for Entra/managed-identity authentication and does not include a database password.

## Startup Parameters & Resource Requirements

| Service | JVM/Runtime Options | Memory | Instance Count |
|---|---|---|---|
| PhotoAlbum local | .NET application; no JVM settings or explicit memory/CPU limit found | Not specified | Not specified |
| PhotoAlbum Azure Container App | .NET 9 runtime image; no explicit `DOTNET_*` runtime options found | `1Gi`; CPU `0.5` | Minimum 1, maximum 3 replicas |

## Startup Dependency Chain

1. Azure provisioning creates SQL Server/Database and Storage Account resources, then configures the Container App and its system-assigned identity. Infrastructure assigns AcrPull and Storage Blob Data Contributor roles and configures the Container App identity as the SQL Server Entra administrator.
2. The Container App starts with `ConnectionStrings__DefaultConnection` configured for Entra/managed-identity authentication. Application startup applies EF Core migrations, so the SQL database and working identity/database permissions must be available before application startup completes.
3. The application creates the local uploads directory on startup. It does not show a runtime dependency on Azure Blob Storage; the Blob endpoint/container variables are provisioned but no application usage was identified.

No explicit service health-check wait, readiness probe, database retry policy, or startup timeout configuration was found in the inspected project and infrastructure files. Azure provisioning hooks wait for ACR role propagation before deployment; that is an infrastructure/deployment readiness step, not an application health check.

## Secrets & Sensitive Configuration

| Secret Reference | Type | Storage (masked) |
|---|---|---|
| `Admin:Password` | Application administrator credential | No value in repository; expected from external configuration or local User Secrets (`[NOT CONFIGURED IN REPOSITORY]`). |
| SQL Server administrator credential in `infra/main.bicep` | Infrastructure provisioning credential | Generated in the Bicep template and supplied to the SQL Server resource (`[MASKED]`); no Key Vault reference or separate secret store was found. |
| `ConnectionStrings:DefaultConnection` | Database connection string | LocalDB development value is non-secret; Azure value uses Entra/managed identity and is supplied as a Container App environment variable. |
| `.env` / `RESOURCE_GROUP` | Deployment environment configuration | `.env` is ignored by Git; `.env.example` contains only an empty resource-group placeholder. |

### Secrets Provisioning Workflow

For local development, the project declares a .NET User Secrets identifier, but no committed admin password or specific setup workflow was found. The administrator password must be supplied through external configuration (for example, User Secrets or a protected environment variable); the application rejects login when it is absent. For Azure deployment, Bicep provisions SQL Server with a template-generated administrator credential, while the application receives a separate SQL connection string configured for Entra/managed-identity authentication. The Container App has a system-assigned identity and receives role assignments for ACR and Storage; no Key Vault, service-principal secret, or documented RBAC process for retrieving application passwords was found.

## Feature Flags

| Flag Name | Default | Controlled By |
|---|---|---|
| No feature-flag framework or rollout flags found | N/A | N/A |
| `IsTestEnvironment` (startup behavior switch, not a feature rollout flag) | `false` | Application configuration; when true, database migrations are skipped. |

## Framework & Runtime Versions

| Component | Version | Source |
|---|---|---|
| .NET target framework | `net9.0` | `PhotoAlbum/PhotoAlbum.csproj`, `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| ASP.NET Core runtime | 9.0 | .NET 9 target and `Dockerfile` runtime image |
| Entity Framework Core Design | 9.0.9 | `PhotoAlbum/PhotoAlbum.csproj` |
| EF Core SQL Server provider | 9.0.9 | `PhotoAlbum/PhotoAlbum.csproj` |
| SixLabors.ImageSharp | 3.1.11 | `PhotoAlbum/PhotoAlbum.csproj` |
| Microsoft.AspNetCore.Mvc.Testing | 9.0.9 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| EF Core InMemory provider | 9.0.9 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| Microsoft.NET.Test.Sdk | 17.12.0 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| xUnit | 2.9.2 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| xUnit Visual Studio runner | 2.8.2 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| Coverlet collector | 6.0.2 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| Docker ASP.NET runtime base image | `mcr.microsoft.com/dotnet/aspnet:9.0` | `Dockerfile` |
| Docker SDK build base image | `mcr.microsoft.com/dotnet/sdk:9.0` | `Dockerfile` |
| Build tool | .NET SDK / MSBuild; SDK pinned by Docker tag for image builds, not pinned locally | `Dockerfile`; no `global.json` found |

> Note: Some runtime and deployment settings may be supplied outside the repository and could not be fully identified.
