# Data Architecture & Persistence Layer

The application has one EF Core entity, `Photo`, persisted in SQL Server, with image binaries stored separately in the local uploads directory. EF Core migrations manage the database schema.

## Database Configuration

| Service/Module | DB Type | Profile | Driver | Connection | Migration Tool |
|---|---|---|---|---|---|
| PhotoAlbum | SQL Server | Default configuration; Development inherits it | Microsoft.EntityFrameworkCore.SqlServer | LocalDB `PhotoAlbumDb` by default; deployment can override the connection string | EF Core Migrations, applied at startup except in test mode |
| PhotoAlbum.Tests | EF Core InMemory | Tests | Microsoft.EntityFrameworkCore.InMemory | In-memory test database | None; schema is configured by EF Core |

The application uses a single relational database context. The initial migration creates the `Photos` table and a descending upload-time index; no seed data was found. See `configuration-inventory.md` for configuration property keys and values.

## Data Ownership per Service

| Service | Tables Owned | ORM Framework | Caching | Notes |
|---|---|---|---|---|
| PhotoAlbum | `Photos` | Entity Framework Core 9 | No data/query cache identified | `PhotoService` coordinates metadata in SQL Server and image files in local storage. |
| PhotoAlbum.Tests | Test-only `Photos` data | Entity Framework Core InMemory | None identified | Tests use an in-memory provider. |

## Entity Model

`Photo` (`PhotoAlbum/Models/Photo.cs`) maps to `Photos`. Its `Id` is the primary key; the remaining properties store filename/path, file metadata, upload timestamp, and optional dimensions. Required and maximum-length constraints are configured on the entity and in `PhotoAlbumContext` (`PhotoAlbum/Data/PhotoAlbumContext.cs`). `UploadedAt` has a descending index. No entity relationships are defined.

```mermaid
erDiagram
    Photo {
        int Id PK
        string OriginalFileName
        string StoredFileName
        string FilePath
        long FileSize
        string MimeType
        datetime UploadedAt
        int Width
        int Height
    }
```

The project has no multi-entity relationships. `PhotoService` persists changes through EF Core `SaveChangesAsync`; EF Core's save operation provides database transaction behavior, but the service does not declare an explicit transaction. File-system operations are outside the database transaction.

## Key Repository Methods

| Service | Repository | Notable Methods | Purpose |
|---|---|---|---|
| PhotoAlbum | No repository interface or class found; `PhotoAlbum/Services/IPhotoService.cs` and `PhotoAlbum/Services/PhotoService.cs` provide the data-access service | `GetAllPhotosAsync(): Task<List<Photo>>`; `GetPhotoByIdAsync(int id): Task<Photo?>`; `UploadPhotoAsync(IFormFile file): Task<UploadResult>`; `DeletePhotoAsync(int id): Task<bool>` | Lists photos by descending upload time, retrieves by primary key, adds photo metadata, and deletes photo metadata. No custom repository query, bulk query, or cross-service aggregation method was found. |

## Caching Strategy

No database, query-result, or application data cache provider was identified. Static assets have response cache headers, and the photo-file page sets a long-lived public cache header; these are HTTP/browser caching behaviors, not a data-layer cache. No TTL or eviction policy for data is configured.

## Data Ownership Boundaries

This is a single application with one `PhotoAlbumContext` and one SQL Server database; no service-isolated stores or cross-service database access patterns were found. `PhotoService` is the application-level owner of photo metadata operations and coordinates them with files in the local uploads directory. Reads and writes use the same EF Core context and table; no CQRS pattern or cross-service aggregation is present.

### Data Classification & Sensitivity

| Entity | Sensitive Fields | Classification (PII/PHI/PCI/None) | Controls in Place |
|---|---|---|---|
| Photo | `OriginalFileName` may contain user-identifying information; the photo image itself may depict identifiable people | Potential PII | No field-level encryption or masking is evident in the entity or database configuration. Database/storage encryption-at-rest was not established from the inspected application files. |

