# API & Service Communication Contracts

The application exposes a small Razor Pages API surface for gallery browsing, multipart photo upload, photo-file retrieval, photo detail/delete operations, and administrator login. Communication is primarily synchronous within one deployable web application.

## Service Catalog

| Service | Port | Category | Purpose | Key framework dependencies |
|---|---|---|---|---|
| PhotoAlbum | HTTP 5134 / HTTPS 7055 (development) | API Layer, Business, Infrastructure | Serves Razor Pages and handles photo upload, metadata, retrieval, file serving, and administrator authentication | ASP.NET Core 9 Razor Pages, EF Core 9 SQL Server, Microsoft cookie authentication, SixLabors.ImageSharp |

## API Endpoints Inventory

| Service | Method | Path | Request Type | Response Type |
|---|---|---|---|---|
| PhotoAlbum/Index | GET | `/` | None | Razor page plus HTML gallery; 200 |
| PhotoAlbum/Index | POST | `/Index?handler=Upload` | Multipart form-data `List<IFormFile>` named `files`; antiforgery token | JSON upload summary containing success flags and anonymous uploaded/failed item objects; 200 or 400 when no files |
| PhotoAlbum/Detail | GET | `/Detail/{id}` or `/Detail/{id:int?}` | Integer path/query parameter `id` | Razor detail page; 200, or 404 for missing/null ID |
| PhotoAlbum/Detail | POST | `/Detail/{id}?handler=Delete` | Integer route `id`; antiforgery token | Redirect to `/Index` on success; 302 challenge to `/Login` for anonymous callers; 302 back to detail on failure |
| PhotoAlbum/PhotoFile | GET | `/photo/{id}` | Integer route `id` | Binary image with entity MIME type; 200, 404, or 500 |
| PhotoAlbum/Login | GET | `/Login` | Optional local `ReturnUrl` query value | Razor login page; 200 |
| PhotoAlbum/Login | POST | `/Login` | Form fields `Username`, `Password`, optional `ReturnUrl` | Redirect to local return URL or `/Index`; 200 login page on invalid/configuration failure |
| PhotoAlbum | GET | `/Privacy` | None | Razor page; 200 |
| PhotoAlbum | GET | `/Error` | None | Razor error page; environment-dependent |

## Management & Observability Endpoints

| Service | Endpoint | Custom Metrics |
|---|---|---|
| PhotoAlbum | `/Error` | None; application logs upload, database, file, and deletion outcomes |
| PhotoAlbum | No dedicated health, readiness, metrics, Swagger, or Prometheus endpoints | None |

## DTOs & Contracts

`Photo` is the service-level domain entity and read/display contract. `UploadResult` is a service-operation result rather than a gateway DTO. Razor upload JavaScript receives an anonymous JSON result shape for successful and failed uploads; it is not backed by a named contract class. Authentication uses form-bound `LoginModel` properties and cookie-issued claims. All models use mutable C# classes; no records or immutable DTO types are present. The upload boundary uses `IFormFile` and multipart form-data. No OpenAPI/Swagger specification, protobuf schema, GraphQL schema, or gateway-level composition DTO exists. JSON serialization uses ASP.NET Core defaults/System.Text.Json conventions.

## Communication Patterns

- **Synchronous/intra-service:** HTTP requests enter Razor Page handlers, which call `IPhotoService` directly. The service uses EF Core synchronously/asynchronously over SQL Server and local filesystem APIs for file operations.
- **External communication:** No REST clients, message brokers, queued events, or outbound HTTP integrations are configured.
- **Resilience:** No retry, circuit breaker, timeout, bulkhead, or fallback framework is configured. Database and filesystem failures are handled by page/service exceptions and user-facing error results; upload rolls back the local file when metadata persistence fails, while delete continues database removal if file removal fails.
- **Gateway/service discovery:** No API gateway or service-discovery mechanism is present; there is one application instance with a direct SQL Server connection and local upload path.
- **Startup:** Startup creates the upload directory, configures HTTPS/static files/authentication, and applies EF migrations unless `IsTestEnvironment` is true. Migration failure is fail-fast.
- **Security posture:** HTTPS redirection and HSTS are configured outside development. Cookie authentication is present, with an `Admin` role claim. Read/gallery/file endpoints and upload are publicly accessible; delete checks authentication and challenges anonymous users. Login uses configured admin credentials and no default password. Delete is not additionally guarded by an authorization role/policy beyond the manual authenticated check. No TLS configuration is present inside the application beyond ASP.NET Core HTTPS redirection; database transport settings are not specified here.

## Service Technology Matrix

| Service | Web | Data Access | Discovery | Gateway | Actuator | Cache | Metrics |
|---|---|---|---|---|---|---|---|
| PhotoAlbum | ASP.NET Core 9 Razor Pages | EF Core 9, SQL Server | None | None | None | Static/photo HTTP cache headers | None |

## Service Communication Sequence

```mermaid
sequenceDiagram
    participant Client
    participant Razor as "Razor Page"
    participant Service as "PhotoService"
    participant Disk as "Upload Directory"
    participant DB as "SQL Server"

    Client->>Razor: POST Index handler Upload
    Razor->>Razor: Verify antiforgery and file list
    alt No files
        Razor-->>Client: 400 no files
    else One or more files
        loop Each file
            Razor->>Service: UploadPhotoAsync IFormFile
            Service->>Service: Validate size and image content
            alt Invalid or oversized
                Service-->>Razor: UploadResult failure
            else Valid image
                Service->>Disk: Save GUID named raster file
                Disk-->>Service: File saved
                Service->>DB: Insert Photo and save
                alt Database save succeeds
                    DB-->>Service: Photo ID
                    Service-->>Razor: UploadResult success
                else Database save fails
                    Service->>Disk: Delete saved file rollback
                    Service-->>Razor: UploadResult failure
                end
            end
        end
        Razor-->>Client: 200 JSON upload summary
    end
```
