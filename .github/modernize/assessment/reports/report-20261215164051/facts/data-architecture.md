# Data Architecture & Persistence Layer

The application has one EF Core entity backed by SQL Server, with uploaded image files stored separately on the local filesystem. EF Core migrations manage the relational schema; tests use EF Core's in-memory provider.

## Database Configuration

| Service/Module | DB Type | Profile | Driver | Connection | Migration Tool |
|---|---|---|---|---|---|
| PhotoAlbum | SQL Server LocalDB | Default/local development | EF Core SQL Server provider | Configured through `DefaultConnection` (see `configuration-inventory.md`) | EF Core migrations; applied at startup unless `IsTestEnvironment` is true |
| PhotoAlbum | Azure SQL / SQL Server | Azure deployment | EF Core SQL Server provider | Production connection is supplied to the container through environment configuration; no credential value is reproduced here | EF Core migrations; startup migration is enabled |
| PhotoAlbum.Tests | EF Core InMemory | Tests | EF Core InMemory provider | Unique in-memory database per test setup | None |

No separate database profile files, seed data, or explicit connection-pool settings were found.

## Data Ownership per Service

| Service | Tables Owned | ORM Framework | Caching | Notes |
|---|---|---|---|---|
| PhotoAlbum (`PhotoService`) | `Photos`; associated image files under the configured upload directory | Entity Framework Core | None identified | SQL metadata and filesystem image content are owned by the same service; image files are not stored in the database |

## Entity Model

`PhotoAlbumContext` maps `Photo` to the `Photos` table and creates a descending index on `UploadedAt`. The entity has no relationships to other entities. Source: `PhotoAlbum/Models/Photo.cs`; mapping: `PhotoAlbum/Data/PhotoAlbumContext.cs`. The scoped `PhotoService` uses EF Core async operations and `SaveChangesAsync`; no explicit transaction API was found.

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

`Width` and `Height` are nullable in the model. The diagram shows the single persisted entity; there are no entity-to-entity relationships.

## Key Repository Methods

No repository interface or repository implementation was found. The service abstraction in `PhotoAlbum/Services/IPhotoService.cs` exposes these notable data operations:

| Service | Repository | Notable Methods | Purpose |
|---|---|---|---|
| PhotoAlbum | `IPhotoService` / `PhotoService` (`PhotoAlbum/Services/IPhotoService.cs`, `PhotoAlbum/Services/PhotoService.cs`) | `GetAllPhotosAsync()` | Reads photos ordered by newest upload |
| PhotoAlbum | `IPhotoService` / `PhotoService` | `GetPhotoByIdAsync(int id)` | Finds a photo by primary key |
| PhotoAlbum | `IPhotoService` / `PhotoService` | `UploadPhotoAsync(IFormFile file)` | Persists image metadata after writing the image file |
| PhotoAlbum | `IPhotoService` / `PhotoService` | `DeletePhotoAsync(int id)` | Removes a photo record and its associated file |

## Caching Strategy

No application data cache, cache provider, or cache-aside/read-through strategy was found. The application adds a one-hour HTTP cache header for static files in `Program.cs`; this is browser/proxy caching, not a data-layer cache.

## Data Ownership Boundaries

There is a single application service and database; no cross-service access or aggregation pattern was identified. Photo metadata is persisted in the shared `Photos` table while binary image content is maintained as files in the configured upload directory. EF Core is the only relational data access layer, and no CQRS split was found.

### Data Classification & Sensitivity

| Entity | Sensitive Fields | Classification (PII/PHI/PCI/None) | Controls in Place |
|---|---|---|---|
| `Photo` | `OriginalFileName` may contain user-supplied identifying information; image content resides in associated files | Potential PII in filenames or image content; no explicit PHI or PCI fields identified | No field-level encryption, masking, or image-content controls were identified in the data model. Database/storage encryption depends on the hosting platform and is not specified in the application model. |
