# API & Service Communication Contracts

PhotoAlbum exposes browser-facing Razor Page routes and handlers, including a JSON upload response and an image-file response. Communication is synchronous request/response with internal asynchronous service and persistence calls; no inter-service APIs or message-based contracts were found.

## Service Catalog

| Service | Port | Category | Purpose |
|---|---|---|---|
| PhotoAlbum | HTTP 5134; HTTPS 7055 | API Layer | Serves the gallery, photo details and files, upload, login, and administrative actions |
| PhotoAlbumDb | LocalDB instance; port not specified | Infrastructure | Stores photo metadata for the application |

The test project is not an independently deployable service. The listed application ports are from the development launch profiles.

## API Endpoints Inventory

| Service | Method | Path | Request Type | Response Type |
|---|---|---|---|---|
| PhotoAlbum | GET | `/` or `/Index` | None | Gallery Razor Page with photo list |
| PhotoAlbum | POST | `/?handler=Upload` | Multipart form with `List<IFormFile>` | JSON upload result; 400 when no files are supplied |
| PhotoAlbum | GET | `/Detail/{id?}` | Optional integer path parameter `id` | Detail Razor Page; 404 when photo is absent |
| PhotoAlbum | POST | `/Detail/{id?}?handler=Delete` | Integer `id` path parameter | Redirect to gallery or detail; unauthenticated requests are challenged |
| PhotoAlbum | GET | `/photo/{id:int}` | Integer `id` path parameter | Image file with stored media type; 404 if missing, 500 on an unexpected error |
| PhotoAlbum | GET | `/Login` | None; optional return URL | Login Razor Page |
| PhotoAlbum | POST | `/Login` | Form-bound username, password, and optional return URL | Redirect after sign-in or login page on failure |
| PhotoAlbum | GET | `/Privacy` | None | Privacy Razor Page |
| PhotoAlbum | GET | `/Error` | None | Error Razor Page |

No API versioning scheme was identified. The upload handler returns a JSON object with uploaded and failed upload results; the application does not declare a separate response DTO for it.

## Management & Observability Endpoints

| Service | Endpoint | Custom Metrics |
|---|---|---|
| PhotoAlbum | None identified | None identified |

No health-check, Swagger/OpenAPI, Actuator, or custom metrics endpoints were found.

## DTOs & Contracts

There are no dedicated immutable request or response DTO classes. The upload handler accepts `IFormFile` items, binds form values through the Login page model, and returns an anonymous JSON response; `UploadResult` is an internal service result used by the page handler. `Photo` is the service-level domain entity returned to page handlers, not a gateway aggregation DTO. No OpenAPI/Swagger specification, protobuf schema, GraphQL schema, or custom serialization configuration was identified. JSON responses use ASP.NET Core's framework serialization defaults.

## Communication Patterns

Page handlers call `IPhotoService` directly in-process and await its operations. `PhotoService` makes asynchronous EF Core calls to the SQL Server LocalDB database and asynchronous file operations against local storage. There are no outbound HTTP clients, message brokers, service discovery mechanisms, API gateways, or gateway aggregation flows. No retry, circuit-breaker, bulkhead, or custom timeout policy was identified.

HTTPS redirection is enabled, with HSTS outside development. Cookie authentication is configured; photo viewing and upload are not shown as requiring authentication, while the delete handler checks that the user is authenticated. No API-level role check or TLS policy beyond HTTPS redirection and production HSTS was identified.

## Service Technology Matrix

| Service | Web | Data Access | Discovery | Gateway | Actuator | Cache | Metrics |
|---|---|---|---|---|---|---|---|
| PhotoAlbum | Razor Pages | EF Core | None | None | None | None identified | None identified |
| PhotoAlbumDb | None | SQL Server LocalDB | None | None | None | None | None |

## Service Communication Sequence

```mermaid
sequenceDiagram
    participant Client as "Browser"
    participant Pages as "Razor Page Handler"
    participant Service as "PhotoService"
    participant Image as "ImageSharp"
    participant Files as "Local File Storage"
    participant EF as "Entity Framework Core"
    participant DB as "PhotoAlbumDb"

    Client->>Pages: POST /?handler=Upload with image files
    Pages->>Service: UploadPhotoAsync for each file
    Service->>Image: Identify image content and dimensions
    Image-->>Service: Image format and dimensions
    Service->>Files: Write generated image file
    Service->>EF: Add photo metadata and save changes
    EF->>DB: Insert photo metadata
    DB-->>EF: Save result
    EF-->>Service: Save result
    alt Metadata save succeeds
        Service-->>Pages: UploadResult success
        Pages->>Service: GetAllPhotosAsync
        Service->>EF: Query photo metadata
        EF->>DB: Select photos
        DB-->>EF: Photo records
        EF-->>Service: Photo list
        Service-->>Pages: Photo list
        Pages-->>Client: JSON upload result
    else Metadata save fails
        Service->>Files: Delete image file during rollback
        Service-->>Pages: UploadResult failure
        Pages-->>Client: JSON failure entry
    end
```
