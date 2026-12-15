# Configuration & Externalized Settings Inventory

The project has application JSON settings, launch profiles, environment-based deployment settings, and infrastructure templates. Local secrets are supported through .NET user secrets and deployment values are supplied at runtime; no secret values are included below.

## Configuration Sources

| Source | Type | Path/Location | Notes |
|---|---|---|---|
| Application settings | JSON | `PhotoAlbum/appsettings.json` | Default application, logging, upload, connection-string, and host settings |
| Development settings | JSON | `PhotoAlbum/appsettings.Development.json` | Development logging and detailed-error overrides |
| Launch profiles | JSON | `PhotoAlbum/Properties/launchSettings.json` | `http` and `https` local profiles; both set `ASPNETCORE_ENVIRONMENT=Development` |
| .NET user secrets | User Secrets | `PhotoAlbum/PhotoAlbum.csproj` (`UserSecretsId`) | Secret storage supported for local development; actual user-secret values are outside the repository |
| Azure deployment settings | Shell/environment | `deploy-to-azure.sh` | Sets production environment and injects the database connection configuration at deployment time |
| Azure infrastructure template | ARM JSON | `infra/main.json` | Declares cloud resources and sensitive deployment parameters; any password values are intentionally masked in this inventory |
| Azure Developer CLI config | YAML | `azure.yaml` | References the container image/Dockerfile for deployment |
| Azure setup environment example | Environment template | `.env.example` | Documents `RESOURCE_GROUP`; value is blank in the example |
| Container build/runtime | Dockerfile | `Dockerfile` | Uses .NET 9.0 SDK and ASP.NET runtime images; exposes port 8080 |

No `appsettings.Production.json`, Docker Compose configuration, Kubernetes manifests, external configuration repository, or application-level Key Vault/Vault client configuration was found.

## Build Profiles

| Profile | Activation | Purpose | Key Dependencies/Plugins |
|---|---|---|---|
| Debug | Default `dotnet build` configuration | Development build | No conditional profile-specific dependencies identified |
| Release | `dotnet build/publish -c Release`; used in `Dockerfile` | Optimized deployment build | No conditional profile-specific dependencies identified |

The project files define no custom MSBuild configurations, conditional compilation symbols, or dependency profiles.

## Runtime Profiles

| Profile | Activation Method | Config Files | Key Overrides |
|---|---|---|---|
| Development | Local launch profiles set `ASPNETCORE_ENVIRONMENT=Development` | `appsettings.json`, `appsettings.Development.json`, launch settings | Detailed errors enabled; more verbose ASP.NET Core and EF Core logging |
| Production | Deployment script sets `ASPNETCORE_ENVIRONMENT=Production` | `appsettings.json` plus environment-provided settings | Database connection is injected through `ConnectionStrings__DefaultConnection`; no Production JSON file found |
| Other/default | ASP.NET Core environment defaults when not otherwise set | `appsettings.json` | No other environment-specific settings file found |
| Tests | Test harness/configuration | Test project and test setup | `IsTestEnvironment` can suppress startup migrations; service tests configure EF Core InMemory and upload settings in test code |

## Properties Inventory

### PhotoAlbum

| Property Key | Default | Profiles | Source |
|---|---|---|---|
| `ConnectionStrings:DefaultConnection` | LocalDB connection (value intentionally not repeated) | Default/local; replaced in Azure deployment | `PhotoAlbum/appsettings.json`; production environment variable `ConnectionStrings__DefaultConnection` |
| `FileUpload:MaxFileSizeBytes` | `10485760` | Default; tests supply a test configuration | `PhotoAlbum/appsettings.json`; read with fallback `10485760` |
| `FileUpload:AllowedMimeTypes` | `image/jpeg`, `image/png`, `image/gif`, `image/webp` | Default; test setup supplies values | `PhotoAlbum/appsettings.json`; read with matching fallback list |
| `FileUpload:MaxFilesPerUpload` | `10` | Default | `PhotoAlbum/appsettings.json`; no use found in application code |
| `FileUpload:UploadPath` | `wwwroot/uploads` | Default; tests supply a temporary path | `PhotoAlbum/appsettings.json`; application code fallback is `wwwroot/uploads` |
| `Logging:LogLevel:Default` | `Information` | Development overrides to `Debug` | `appsettings.json`, `appsettings.Development.json` |
| `Logging:LogLevel:Microsoft.AspNetCore` | `Warning` | Development overrides to `Information` | `appsettings.json`, `appsettings.Development.json` |
| `Logging:LogLevel:Microsoft.EntityFrameworkCore` | Not set in base settings | Development sets `Information` | `appsettings.Development.json` |
| `Admin:Username` | `admin` | Default; may be overridden by configuration | `PhotoAlbum/appsettings.json`; login code also uses fallback `admin` |
| `Admin:Password` | Not configured in repository | Supply through secure configuration at runtime | Read from application configuration; no value is exposed here |
| `AllowedHosts` | `*` | Default | `PhotoAlbum/appsettings.json` |
| `DetailedErrors` | Not set in base settings | Development sets `true` | `PhotoAlbum/appsettings.Development.json` |
| `IsTestEnvironment` | `false` when absent | Tests may set `true` | Application configuration read by `Program.cs`; no repository default declaration found |

### Deployment and tooling

| Property Key | Default | Profiles | Source |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | Framework default if unset | Development locally; Production in deployment | Launch profiles and `deploy-to-azure.sh` |
| `ConnectionStrings__DefaultConnection` | Not set in deployment config | Production | Deployment script; secret/credential material is not reproduced |
| `RESOURCE_GROUP` | Blank in example | Azure setup/deployment | `.env.example`; supply locally as needed |

## Startup Parameters & Resource Requirements

| Service | JVM/Runtime Options | Memory | Instance Count |
|---|---|---|---|
| PhotoAlbum container | `dotnet PhotoAlbum.dll`; container image uses ASP.NET Core 9.0; port 8080 exposed | No explicit memory limit found | No explicit instance count or scaling configuration found |

No JVM parameters, CPU allocation, or explicit container resource requests/limits were found.

## Startup Dependency Chain

1. The PhotoAlbum container starts the ASP.NET Core application.
2. During startup, the application creates the uploads directory and applies EF Core migrations unless `IsTestEnvironment` is enabled. Database availability is therefore required for normal startup to complete.
3. In Azure deployment, the SQL connection configuration is injected into the container. No explicit retry/wait-for-database or service health-check dependency was identified in the inspected application and deployment configuration.

## Secrets & Sensitive Configuration

| Secret Reference | Type | Storage (masked) |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | Database connection configuration | Local default is a trusted LocalDB connection; production value is injected by deployment, `[MASKED]` |
| `Admin:Password` | Application administrator credential | Not present in checked-in JSON; expected from secure external configuration, `[MASKED/NOT CONFIGURED HERE]` |
| SQL administrator password parameter in `infra/main.json` | Infrastructure provisioning secret | Generated by template; value masked and not reproduced |
| Azure SQL connection string constructed by deployment script | Production database connection | Uses Azure Active Directory Default authentication; connection details are represented as deployment-time variables, not disclosed |

### Secrets Provisioning Workflow

Local development can use the .NET User Secrets store associated with the project; no secret values are checked in. Azure deployment obtains the runtime database configuration through the deployment process and passes it to the container as `ConnectionStrings__DefaultConnection`; the script constructs the connection using Azure Active Directory Default authentication. The infrastructure template includes database provisioning parameters, but this inventory does not expose generated or supplied passwords. The application reads `Admin:Password` from configuration, but no repository-managed provisioning step for that value was identified. No application-level Key Vault secret reference or explicit managed-identity/RBAC binding for application secrets was found.

## Feature Flags

| Flag Name | Default | Controlled By |
|---|---|---|
| `IsTestEnvironment` | `false` when absent | Application configuration; when true, skips database migration during startup |

No feature-flag framework or rollout configuration was found.

## Framework & Runtime Versions

| Component | Version | Source |
|---|---|---|
| Target framework | .NET 9.0 (`net9.0`) | `PhotoAlbum/PhotoAlbum.csproj`, `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| ASP.NET Core runtime | 9.0 container image | `Dockerfile` |
| .NET SDK | 9.0 container image | `Dockerfile` |
| Entity Framework Core SQL Server and Design | 9.0.9 | `PhotoAlbum/PhotoAlbum.csproj` |
| Entity Framework Core InMemory | 9.0.9 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| SixLabors.ImageSharp | 3.1.11 | `PhotoAlbum/PhotoAlbum.csproj` |
| ASP.NET Core MVC Testing | 9.0.9 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| Microsoft.NET.Test.Sdk | 17.12.0 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| xUnit | 2.9.2 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| xUnit Visual Studio runner | 2.8.2 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
| Coverlet collector | 6.0.2 | `PhotoAlbum.Tests/PhotoAlbum.Tests.csproj` |
