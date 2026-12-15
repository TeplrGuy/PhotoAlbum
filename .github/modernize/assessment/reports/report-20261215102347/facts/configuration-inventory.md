# Configuration & Externalized Settings Inventory

PhotoAlbum is a single-project ASP.NET Core 9.0 app with a small, straightforward configuration surface: two `appsettings*.json` files, `launchSettings.json`, user-secrets for local credentials, and a single Docker build stage — no external config server or secret store is in use today.

## Configuration Sources

| Source | Type | Path/Location | Notes |
|---|---|---|---|
| `appsettings.json` | .NET base config | `PhotoAlbum/appsettings.json` | Default connection string, file upload limits, logging, admin username |
| `appsettings.Development.json` | .NET environment overlay | `PhotoAlbum/appsettings.Development.json` | Overrides logging verbosity and enables `DetailedErrors` |
| `launchSettings.json` | .NET local debug profiles | `PhotoAlbum/Properties/launchSettings.json` | Defines `http`/`https` profiles, sets `ASPNETCORE_ENVIRONMENT=Development`, local URLs |
| User Secrets | Local secret store (dev-only) | `UserSecretsId=28fdd5b1-4b72-4763-98cc-ac5ebb3f280d` (PhotoAlbum.csproj) | Used in Development for `Admin:Password` (not committed to source) |
| `Dockerfile` | Container build definition | `Dockerfile` (repo root) | Multi-stage build; no environment variables set in image |
| Environment variables (implicit) | Runtime overrides | OS/container environment | `ASPNETCORE_ENVIRONMENT`, `Admin__Password`/`Admin__Username`, `ConnectionStrings__DefaultConnection` can override JSON config via standard ASP.NET Core configuration precedence |

No Spring Cloud Config, Azure App Configuration, Consul, HashiCorp Vault, or AWS AppConfig/Secrets Manager integration is present. No `.env` files or JS/TS config modules exist (this is a pure .NET solution).

## Build Profiles

| Profile | Activation | Purpose | Key Dependencies/Plugins |
|---|---|---|---|
| `Debug` | Default MSBuild configuration (manual `-c Debug` or IDE default) | Local development build with symbols, no optimizations | Same PackageReferences as Release; debug symbols emitted |
| `Release` | Manual `-c Release` (used by Dockerfile build/publish stages) | Optimized build for deployment | `dotnet publish -c Release /p:UseAppHost=false` strips apphost for container use |

No MSBuild conditional compilation symbols, custom build profiles, or Gradle/Maven-style profiles are defined. Both test and main projects target `net9.0` with `Nullable` and `ImplicitUsings` enabled.

## Runtime Profiles

| Profile | Activation Method | Config Files | Key Overrides |
|---|---|---|---|
| Development | `ASPNETCORE_ENVIRONMENT=Development` (set by `launchSettings.json` for both `http`/`https` profiles) | `appsettings.json` + `appsettings.Development.json` | `DetailedErrors=true`; `Logging:LogLevel:Default=Debug`; `Microsoft.EntityFrameworkCore=Information`; EF Core migrations auto-applied on startup |
| Production (implicit) | Any `ASPNETCORE_ENVIRONMENT` value other than `Development` (no `appsettings.Production.json` exists) | `appsettings.json` only | HSTS enabled (`app.UseHsts()`), exception handler redirects to `/Error`; falls back to base `Logging:LogLevel:Default=Information` |
| Test | `IsTestEnvironment=true` configuration value (read via `app.Configuration.GetValue<bool>`) | Set by test host (`WebApplicationFactory`) | Skips automatic `context.Database.MigrateAsync()` on startup; test project uses `Microsoft.EntityFrameworkCore.InMemory` instead of SQL Server |

Only two profiles compose via standard ASP.NET Core layering (`appsettings.json` → `appsettings.{Environment}.json` → environment variables → user secrets in Development). No multi-profile combination (e.g., `prod,azure`) is used.

## Properties Inventory

### PhotoAlbum (web app)

| Property Key | Default (appsettings.json) | Profiles/Overrides | Source |
|---|---|---|---|
| `ConnectionStrings:DefaultConnection` | `Server=(localdb)\mssqllocaldb;Database=PhotoAlbumDb;Trusted_Connection=true;MultipleActiveResultSets=true` | Overridable via `ConnectionStrings__DefaultConnection` env var | `appsettings.json`; consumed in `Program.cs` via `builder.Configuration.GetConnectionString("DefaultConnection")` |
| `FileUpload:MaxFileSizeBytes` | `10485760` (10MB, long) | Not overridden per environment | `appsettings.json`; read via `_configuration.GetValue<long>("FileUpload:MaxFileSizeBytes", 10485760)` in `PhotoService.cs` |
| `FileUpload:AllowedMimeTypes` | `["image/jpeg","image/png","image/gif","image/webp"]` (string array) | Not overridden per environment | `appsettings.json`; read via `GetSection("FileUpload:AllowedMimeTypes").Get<string[]>()` |
| `FileUpload:MaxFilesPerUpload` | `10` (int) | Not overridden per environment | `appsettings.json` |
| `FileUpload:UploadPath` | `wwwroot/uploads` (string) | Not overridden per environment | `appsettings.json` (also referenced in project docs/CLAUDE.md) |
| `Logging:LogLevel:Default` | `Information` | Development → `Debug` | `appsettings.json`, `appsettings.Development.json` |
| `Logging:LogLevel:Microsoft.AspNetCore` | `Warning` | Development → `Information` | `appsettings.json`, `appsettings.Development.json` |
| `Logging:LogLevel:Microsoft.EntityFrameworkCore` | *(not set)* | Development → `Information` | `appsettings.Development.json` only |
| `DetailedErrors` | *(not set, defaults false)* | Development → `true` | `appsettings.Development.json` only |
| `Admin:Username` | `admin` (string) | None defined; can be overridden via `Admin__Username` env var or user secrets | `appsettings.json`; read via `_configuration["Admin:Username"] ?? "admin"` in `Login.cshtml.cs` |
| `Admin:Password` | *(not set — must be supplied)* | Expected via User Secrets in Development, environment variable (`Admin__Password`) in other environments | Not present in any checked-in `appsettings*.json`; absence triggers "Admin account is not configured" error |
| `AllowedHosts` | `*` (string) | Not overridden per environment | `appsettings.json` |
| `IsTestEnvironment` | *(not set, defaults false)* | Set to `true` by test host configuration | Read via `app.Configuration.GetValue<bool>("IsTestEnvironment")` in `Program.cs`; gates startup EF migration |

## Startup Parameters & Resource Requirements

| Service | JVM/Runtime Options | Memory | Instance Count |
|---|---|---|---|
| PhotoAlbum (web) | .NET 9 runtime (`dotnet PhotoAlbum.dll`); no explicit heap/GC flags set; form options configured in code: `MultipartBodyLengthLimit=10485760`, `ValueLengthLimit=10485760`, `MultipartBoundaryLengthLimit=128` | Not constrained — no Docker `mem_limit`, no Kubernetes manifests, no `runtimeconfig.json` GC overrides found | Single instance; no orchestration/scaling config (no docker-compose, no K8s manifests, no Dockerfile `ENV` memory limits) |

`Dockerfile` exposes port `8080` (`EXPOSE 8080`) but sets no environment variables, no `--memory`/`--cpus` constraints, and no `ASPNETCORE_URLS`/`ASPNETCORE_ENVIRONMENT` overrides at the image level — these would need to be supplied at `docker run`/deployment time.

## Startup Dependency Chain

1. **PhotoAlbum (web app)** starts and, unless `IsTestEnvironment=true`, immediately calls `context.Database.MigrateAsync()` against the SQL Server/LocalDB instance referenced by `ConnectionStrings:DefaultConnection` — this is an in-process dependency wait, not an external health check.
   - On migration failure, the exception is logged and rethrown, causing the app to fail fast at startup (no retry/backoff).
2. **wwwroot/uploads directory** is created synchronously at startup (`Directory.CreateDirectory`) before the web host begins serving requests — a local filesystem dependency, not a network one.
3. No `docker-compose.yml`, Kubernetes manifests, or `dockerize`/wait-for-it scripts exist in this repository, so there is no documented orchestrated startup order between PhotoAlbum and its SQL Server dependency; it must be externally ensured that a reachable SQL Server/LocalDB instance exists before (or quickly after) the app starts, since the app will throw on migration failure.
4. No discovery server, config server, or gateway components are present — this is a single deployable unit.

## Secrets & Sensitive Configuration

| Secret Reference | Type | Storage (masked) |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | SQL connection string | `[MASKED]` — currently uses `Trusted_Connection=true` (Windows integrated auth, no embedded password) in checked-in config; any future SQL-auth connection string with a password should move to user secrets/env vars |
| `Admin:Password` | Admin login credential | `[MASKED]` — not present in any checked-in `appsettings*.json`; sourced from User Secrets (Development) or environment variable in other environments |
| `UserSecretsId` | Local secret store identifier | `28fdd5b1-4b72-4763-98cc-ac5ebb3f280d` (GUID is not itself sensitive; it only indexes to the local secrets store file, which is excluded from source control) |

No KeyVault URIs, Vault paths, Jasypt/DPAPI-encrypted values, or sealed secrets are present in this codebase.

### Secrets Provisioning Workflow

- **Secret source**: ASP.NET Core User Secrets (`dotnet user-secrets`) for local Development; plain environment variables (e.g., `Admin__Password`, `ConnectionStrings__DefaultConnection`) assumed for other environments since no secret-store SDK (Azure.Security.KeyVault, Vault client, AWS SDK) is referenced in `PhotoAlbum.csproj`.
- **Identity/access model**: None configured — no managed identity, service principal, or RBAC references exist in the codebase. Any production secret delivery mechanism (e.g., Key Vault with managed identity) would need to be added as part of a future Azure migration.
- **Provisioning sequence**: Developer runs `dotnet user-secrets set "Admin:Password" "<value>"` locally; the value is read at runtime via the standard `IConfiguration` provider chain and never written to `appsettings*.json`. In non-Development environments, the equivalent value must be supplied as an environment variable before the process starts, or the app will display "Admin account is not configured."
- **Which services need which secrets**: The single PhotoAlbum web app needs the `Admin:Password` secret (gates the `/Login` admin authentication flow) and, if SQL authentication (rather than trusted/integrated auth) is used, a password embedded in `ConnectionStrings:DefaultConnection`.

## Feature Flags

No feature flag framework (LaunchDarkly, Unleash, .NET `Microsoft.FeatureManagement`), `IFeatureManager` usage, or custom toggle service was found in the codebase. The closest construct is the `IsTestEnvironment` configuration boolean, which functions as a single startup-behavior switch (skips EF Core auto-migration) rather than a general-purpose feature flag.

| Flag Name | Default | Controlled By |
|---|---|---|
| `IsTestEnvironment` | `false` | `IConfiguration` value `IsTestEnvironment`, set to `true` by the integration test host (`WebApplicationFactory`) to bypass the real database migration path in `Program.cs` |

## Framework & Runtime Versions

| Component | Version | Source |
|---|---|---|
| .NET target framework | `net9.0` | `PhotoAlbum.csproj`, `PhotoAlbum.Tests.csproj` |
| ASP.NET Core | 9.0 (implicit via `Microsoft.NET.Sdk.Web`, no explicit framework reference version) | `PhotoAlbum.csproj` |
| Microsoft.EntityFrameworkCore.SqlServer | `9.0.9` | `PhotoAlbum.csproj` |
| Microsoft.EntityFrameworkCore.Design | `9.0.9` | `PhotoAlbum.csproj` |
| Microsoft.EntityFrameworkCore.InMemory | `9.0.9` | `PhotoAlbum.Tests.csproj` |
| SixLabors.ImageSharp | `3.1.11` | `PhotoAlbum.csproj` |
| Microsoft.AspNetCore.Mvc.Testing | `9.0.9` | `PhotoAlbum.Tests.csproj` |
| Microsoft.NET.Test.Sdk | `17.12.0` | `PhotoAlbum.Tests.csproj` |
| xunit | `2.9.2` | `PhotoAlbum.Tests.csproj` |
| xunit.runner.visualstudio | `2.8.2` | `PhotoAlbum.Tests.csproj` |
| coverlet.collector | `6.0.2` | `PhotoAlbum.Tests.csproj` |
| Docker base image (runtime) | `mcr.microsoft.com/dotnet/aspnet:9.0` | `Dockerfile` (`base`/`final` stages) |
| Docker build/SDK image | `mcr.microsoft.com/dotnet/sdk:9.0` | `Dockerfile` (`build` stage) |

> Note: No Maven/Gradle/npm/yarn build tool is present (pure .NET solution); MSBuild version is determined by the installed .NET SDK, not pinned in a `global.json` (none found in the repository).
