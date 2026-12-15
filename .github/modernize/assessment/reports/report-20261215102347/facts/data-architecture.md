# Data Architecture & Persistence Layer

The data layer consists of a single relational entity (`Photo`) persisted via EF Core 9.0 against SQL Server, accessed through one service abstraction (`IPhotoService`/`PhotoService`).

## Database Configuration

| Service/Module | DB Type | Profile | Driver | Connection | Migration Tool |
|---|---|---|---|---|---|
| PhotoAlbum (web app) | SQL Server (LocalDB) | Default / Development | `Microsoft.EntityFrameworkCore.SqlServer` 9.0.9 | `ConnectionStrings:DefaultConnection` → `Server=(localdb)\mssqllocaldb;Database=PhotoAlbumDb;Trusted_Connection=true;MultipleActiveResultSets=true` (see `configuration-inventory.md` for full key inventory) | EF Core Migrations (`PhotoAlbum.Migrations`) |
| PhotoAlbum.Tests (integration/unit tests) | EF Core InMemory provider | Test (`IsTestEnvironment=true`) | `Microsoft.EntityFrameworkCore.InMemory` | Per-test unique database name (`Guid.NewGuid()`) | None — schema created implicitly by InMemory provider; EF migrations are skipped when `IsTestEnvironment` is set |

Schema management is fully delegated to EF Core Migrations: a single `InitialCreate` migration defines the `Photos` table, and `Program.cs` calls `context.Database.MigrateAsync()` on startup in all non-test environments (fail-fast on migration error). No `data.sql`/seed scripts exist; the table starts empty and is populated only through the upload workflow.

## Data Ownership per Service

| Service | Tables Owned | ORM Framework | Caching | Notes |
|---|---|---|---|---|
| PhotoAlbum (monolith) | `Photos` | EF Core 9.0 (`PhotoAlbumContext`) | None | Single bounded context; one `DbSet<Photo>`; binary image bytes are not stored in the DB — only metadata, while actual files live on disk under `wwwroot/uploads` (GUID-named) |

## Entity Model

```mermaid
erDiagram
    Photo {
        int Id PK
        string OriginalFileName "max length 255"
        string StoredFileName "max length 255, GUID based"
        string FilePath "max length 500, relative path"
        long FileSize
        string MimeType "max length 50"
        datetime UploadedAt "indexed, descending"
        int Width "nullable"
        int Height "nullable"
    }
```

> Note: The entity model consists of a single table. There are no foreign keys, navigation properties, or related entities — `Photo` is a standalone record with no bidirectional relationships. No `[Transactional]`-style scope is used at the EF Core level beyond the implicit `SaveChangesAsync` call; the service layer instead implements compensating cleanup (deleting the saved file) if `SaveChangesAsync` fails.

## Key Repository Methods

| Service | Repository | Notable Methods | Purpose |
|---|---|---|---|
| PhotoAlbum | `PhotoService` (via `PhotoAlbumContext.Photos`, no separate repository interface) | `GetAllPhotosAsync()` → `Photos.OrderByDescending(p => p.UploadedAt).ToListAsync()` | Retrieves full gallery in reverse-chronological order using the `IX_Photos_UploadedAt` descending index |
| PhotoAlbum | `PhotoService` | `GetPhotoByIdAsync(int id)` → `Photos.FindAsync(id)` | Primary-key lookup for detail/file-serving pages |
| PhotoAlbum | `PhotoService` | `UploadPhotoAsync(IFormFile file)` → `Photos.AddAsync` + `SaveChangesAsync` | Persists new photo metadata after content-based image validation; rolls back saved file on DB failure |
| PhotoAlbum | `PhotoService` | `DeletePhotoAsync(int id)` → `Photos.FindAsync` + `Photos.Remove` + `SaveChangesAsync` | Deletes DB record and associated file from disk |

There is no standalone `IPhotoRepository`; `IPhotoService` combines repository and business-logic responsibilities directly against the `DbContext`.

## Caching Strategy

No caching layer is present. There is no `IMemoryCache`, `IDistributedCache`, Redis, or `[ResponseCache]`/output-cache usage for photo data. Every page load queries `Photos` directly via EF Core. Static file responses (images under `wwwroot/uploads`) do receive browser-side caching via a `Cache-Control: public, max-age=3600` header set in `Program.cs`, but this is HTTP response caching of static assets, not an application/data cache.

## Data Ownership Boundaries

The application is a single-service monolith with one isolated data store (`PhotoAlbumDb`) owned exclusively by the `PhotoAlbum` web app — there are no other services or databases to share or federate across. All reads and writes go through the same `PhotoAlbumContext`; there is no CQRS separation, no cross-service data access, and no gateway-level aggregation pattern, since there is only one consumer of the `Photos` table. The binary photo content itself is stored out-of-band on the local filesystem (`wwwroot/uploads/<guid>.<ext>`), while the database holds only metadata — this split is the key boundary to account for in any migration (e.g., to Azure Blob Storage, where `FilePath`/`StoredFileName` would need to map to blob URIs/keys).

### Data Classification & Sensitivity

| Entity | Sensitive Fields | Classification (PII/PHI/PCI/None) | Controls in Place |
|---|---|---|---|
| Photo | `OriginalFileName` (may incidentally contain a user-chosen file name) | Low-risk / potential indirect PII | No encryption-at-rest, masking, or field-level access control configured; stored as plain `nvarchar` |
| Photo | None of the other fields (`StoredFileName`, `FilePath`, `FileSize`, `MimeType`, `UploadedAt`, `Width`, `Height`) | None | N/A |

No PHI or PCI data is present anywhere in the entity model. The uploaded image files themselves (binary content on disk) may contain embedded EXIF metadata (e.g., GPS location, device info) which is not stripped or classified by the application, but this is outside the scope of the relational data model documented here.
