# API & Service Communication Contracts

PhotoAlbum exposes a small, single-service surface of 6 Razor Pages handlers (page GET/POST actions, not REST controllers) plus one file-streaming endpoint; all communication is synchronous HTTP within a single deployable unit — no inter-service calls exist.

## Service Catalog

| Service | Port | Category | Purpose |
|---|---|---|---|
| PhotoAlbum (web app) | 8080 (container, via `EXPOSE 8080` in Dockerfile); Kestrel default dev ports otherwise | API Layer / Business (monolith) | ASP.NET Core 9.0 Razor Pages app providing photo gallery upload, browsing, detail view, file serving, and admin login/delete |

> Note: This is a single-project solution (`PhotoAlbum.sln` → `PhotoAlbum.csproj` + `PhotoAlbum.Tests.csproj`). There is no API gateway, no separate backend services, and no `docker-compose.yml` defining multiple containers — only a single `Dockerfile` for the web app.

## API Endpoints Inventory

| Service | Method | Path | Request Type | Response Type |
|---|---|---|---|---|
| PhotoAlbum | GET | `/Index` (`/`) | — | HTML Page, `List<Photo>` (gallery view model) |
| PhotoAlbum | POST | `/Index?handler=Upload` | `List<IFormFile>` (multipart form, up to 10 files, 10MB cap) | `JsonResult` — `{ success, uploadedPhotos[], failedUploads[] }` |
| PhotoAlbum | GET | `/Detail/{id}` | Path param `int? id` | HTML Page, `Photo` + `PreviousPhotoId`/`NextPhotoId`; 404 if not found |
| PhotoAlbum | POST | `/Detail/{id}?handler=Delete` | Path param `int id`; requires authenticated cookie session | `RedirectToPage("/Index")`; `Challenge()` (302 to login) if unauthenticated; redirect back with `TempData["Error"]` on failure |
| PhotoAlbum | GET | `/PhotoFile/{id}` | Path/query param `int? id` | Raw file bytes (`FileResult`) with `MimeType` content-type, `Cache-Control`/`ETag` headers; 404 if photo or physical file missing; 500 on error |
| PhotoAlbum | GET | `/Login` | Query param `ReturnUrl` (optional) | HTML Page |
| PhotoAlbum | POST | `/Login` | Form-bound `Username`, `Password`, `ReturnUrl` | `LocalRedirect`/`RedirectToPage("/Index")` on success; re-rendered `Page()` with `ErrorMessage` on failure |
| PhotoAlbum | GET | `/Privacy` | — | HTML Page |
| PhotoAlbum | GET | `/Error` | — | HTML Page (exception/problem details) |

No API versioning scheme is present (no URL/header/query version markers) — expected for a server-rendered page application rather than a published API.

## Management & Observability Endpoints

No management, health-check, or metrics endpoints were found (no Actuator equivalents, no `/health`/`/healthz`, no Swagger/OpenAPI UI, no custom metrics annotations). Error handling is routed through `/Error` only in non-Development environments via `UseExceptionHandler`.

## DTOs & Contracts

- **`Photo`** (`Models/Photo.cs`) — service-level domain entity, used directly as both EF Core entity and page/response model (no separate read DTO). Mutable class; returned in `Index`, `Detail`, and `PhotoFile` handlers. Full field list and persistence annotations are documented in `data-architecture.md`.
- **`UploadResult`** (`Models/UploadResult.cs`) — internal service-layer transfer object returned by `IPhotoService.UploadPhotoAsync`; mutable class (`Success`, `PhotoId`, `FileName`, `ErrorMessage`). Not serialized directly to clients — `Index.cshtml.cs` reshapes it into anonymous JSON objects (`uploadedPhotos`/`failedUploads`) before returning `JsonResult`.
- **Anonymous response types** — the `OnPostUploadAsync` handler projects `Photo` fields into ad hoc anonymous objects (`id`, `originalFileName`, `filePath`, `uploadedAt`, `fileSize`, `width`, `height`) rather than using a dedicated response DTO; these are effectively immutable per-request objects.
- No OpenAPI/Swagger specification, protobuf schema, or GraphQL schema exists in the project.
- Serialization uses the ASP.NET Core default `System.Text.Json` for `JsonResult`; no custom serializer/converter configuration was found.

## Communication Patterns

- **Synchronous only**: All interactions are standard HTTP request/response handled by Razor Pages handlers (`OnGetAsync`/`OnPostAsync`) calling directly into `IPhotoService` → `PhotoAlbumContext` (EF Core/SQL Server) in-process. No outbound HTTP clients (`HttpClient`, `RestTemplate`, gRPC) to other services exist.
- **Asynchronous/messaging**: None. No message queues, event buses, or pub/sub integrations are present.
- **Resilience patterns**: None implemented — no circuit breaker (Polly/Resilience4j), retry policy, timeout configuration, or bulkhead pattern was found anywhere in the codebase. The only defensive pattern is a try/catch-and-log around DB and file I/O in each page handler, falling back to empty lists or `NotFound()`/`StatusCode(500)`.
- **Service discovery / gateway / load balancing**: Not applicable — single deployable service, no gateway, no discovery client, no client-side load balancer.
- **Gateway aggregation/composition**: Not applicable — there is no gateway or multi-service composition; `Detail` page performs its own in-process "aggregation" by fetching all photos once and deriving previous/next IDs client-side within the same handler.
- **Startup dependency chain**: On startup the app runs `context.Database.MigrateAsync()` against SQL Server before serving requests (skipped when `IsTestEnvironment` is set); if migration fails the app throws and fails fast, so API availability depends on the database being reachable at boot. Full startup/readiness configuration is covered in `configuration-inventory.md`.
- **Security posture**: Transport security is enabled via `UseHttpsRedirection()` and `UseHsts()` (non-Development only). Authentication is cookie-based (`CookieAuthenticationDefaults`, login at `/Login`) for a single hardcoded "Admin" role, protecting only the photo-delete handler (`OnPostDeleteAsync` checks `User.Identity.IsAuthenticated` and issues `Challenge()`); no `[Authorize]`/`@PreAuthorize`-style policy decorations or RBAC exist beyond this single check. All GET endpoints (gallery, detail, file serving) and the upload POST handler are unauthenticated and publicly accessible — upload and file retrieval have no authorization checks.

## Service Technology Matrix

| Service | Web | Data Access | Discovery | Gateway | Health Checks | Cache | Metrics |
|---|---|---|---|---|---|---|---|
| PhotoAlbum | ASP.NET Core Razor Pages (MVC-style page handlers) | EF Core 9.0 (SQL Server) | None | None | None | HTTP response caching headers only (`Cache-Control` on static files and `PhotoFile`) | None |

## Service Communication Sequence

```mermaid
sequenceDiagram
    participant Client
    participant IndexPage as "Index Page Handler"
    participant DetailPage as "Detail Page Handler"
    participant PhotoFilePage as "PhotoFile Page Handler"
    participant LoginPage as "Login Page Handler"
    participant PhotoSvc as "IPhotoService"
    participant DB as "SQL Server (EF Core)"
    participant Disk as "wwwroot/uploads (Disk)"

    Client->>IndexPage: GET /Index
    IndexPage->>PhotoSvc: GetAllPhotosAsync()
    PhotoSvc->>DB: SELECT Photos ORDER BY UploadedAt DESC
    DB-->>PhotoSvc: Photo rows
    PhotoSvc-->>IndexPage: List Photo
    IndexPage-->>Client: 200 HTML Gallery

    Client->>IndexPage: POST /Index?handler=Upload (multipart files)
    IndexPage->>PhotoSvc: UploadPhotoAsync(file)
    PhotoSvc->>Disk: Save file (GUID name)
    PhotoSvc->>DB: INSERT Photo (with rollback if save fails)
    alt Upload succeeds
        DB-->>PhotoSvc: Photo.Id
        PhotoSvc-->>IndexPage: UploadResult(Success=true)
        IndexPage-->>Client: 200 JSON { uploadedPhotos }
    else Validation/IO failure
        PhotoSvc-->>IndexPage: UploadResult(Success=false, ErrorMessage)
        IndexPage-->>Client: 200 JSON { failedUploads }
    end

    Client->>DetailPage: GET /Detail/{id}
    DetailPage->>PhotoSvc: GetAllPhotosAsync()
    PhotoSvc->>DB: SELECT Photos
    DB-->>PhotoSvc: Photo rows
    PhotoSvc-->>DetailPage: List Photo
    DetailPage-->>Client: 200 HTML Detail (or 404 Not Found)

    Client->>PhotoFilePage: GET /PhotoFile/{id}
    PhotoFilePage->>PhotoSvc: GetPhotoByIdAsync(id)
    PhotoSvc->>DB: SELECT Photo WHERE Id
    DB-->>PhotoSvc: Photo
    PhotoFilePage->>Disk: Read file bytes
    Disk-->>PhotoFilePage: byte[]
    PhotoFilePage-->>Client: 200 File(bytes, MimeType) with ETag/Cache-Control

    Client->>DetailPage: POST /Detail/{id}?handler=Delete
    alt Authenticated (Admin cookie)
        DetailPage->>PhotoSvc: DeletePhotoAsync(id)
        PhotoSvc->>DB: DELETE Photo
        PhotoSvc->>Disk: Delete file
        DetailPage-->>Client: 302 Redirect to /Index
    else Not authenticated
        DetailPage-->>Client: 302 Challenge -> /Login
        Client->>LoginPage: POST /Login (Username, Password)
        LoginPage->>LoginPage: FixedTimeEquals credential check
        LoginPage-->>Client: 302 SignIn cookie + Redirect to ReturnUrl
    end
```
