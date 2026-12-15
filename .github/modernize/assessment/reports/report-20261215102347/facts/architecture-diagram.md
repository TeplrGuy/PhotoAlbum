# Architecture Diagram

PhotoAlbum is a monolithic ASP.NET Core 9.0 Razor Pages application that lets authenticated admins upload photos and the public browse a gallery, backed by SQL Server for metadata and local disk storage for image bytes.

## Application Architecture

```mermaid
flowchart TD
    subgraph Client["Client Layer"]
        Browser["Web Browser"]
    end
    subgraph App["Application Layer - ASP.NET Core 9.0 Razor Pages"]
        Pages["Razor Pages (Index, Detail, Login, PhotoFile)"]
        Auth["Cookie Authentication and Authorization"]
        PhotoSvc["PhotoService (IPhotoService)"]
    end
    subgraph Data["Data Layer"]
        EF["EF Core 9.0 (PhotoAlbumContext)"]
        DB[("SQL Server LocalDB - PhotoAlbumDb")]
        Disk[("Local Disk Storage - wwwroot/uploads")]
    end
    subgraph External["External Libraries"]
        ImageSharp["SixLabors.ImageSharp (image processing)"]
    end

    Browser -->|"HTTPS requests"| Pages
    Pages -->|"login / delete require"| Auth
    Pages -->|"upload, list, get, delete"| PhotoSvc
    PhotoSvc -->|"EF Core CRUD"| EF
    EF -->|"SQL queries"| DB
    PhotoSvc -->|"save/read/delete file bytes"| Disk
    PhotoSvc -->|"extract dimensions, validate image"| ImageSharp
    Disk -->|"served as static files + PhotoFile endpoint"| Pages
```

### Technology Stack Summary

| Layer | Technology | Version | Purpose |
|---|---|---|---|
| Presentation | ASP.NET Core Razor Pages | 9.0 | Server-rendered gallery UI, upload form, admin login |
| Authentication | ASP.NET Core Cookie Authentication | 9.0 | Protects state-changing operations (photo delete) behind admin login |
| Business Logic | PhotoService / IPhotoService | - | Upload validation, file persistence, image metadata extraction, transactional cleanup |
| Image Processing | SixLabors.ImageSharp | 3.1.11 | Reads uploaded image dimensions and validates image content |
| Data Access | Entity Framework Core (SQL Server provider) | 9.0.9 | ORM mapping Photo entity to relational storage, applies migrations on startup |
| Database | SQL Server LocalDB | - | Stores photo metadata (filenames, size, MIME type, dimensions, timestamps) |
| File Storage | Local filesystem | - | Stores actual image binaries under wwwroot/uploads with GUID-based names |

### Data Storage & External Services

The application persists photo metadata (original/stored filenames, MIME type, size, dimensions, upload timestamp) in a SQL Server LocalDB database (`PhotoAlbumDb`) accessed through EF Core's `PhotoAlbumContext`, with migrations applied automatically on startup outside the test environment. The actual image binaries are stored directly on local disk in `wwwroot/uploads`, decoupled from the database via a `FilePath`/`StoredFileName` reference, and served either as static files or indirectly through the `PhotoFile` Razor Page endpoint. There are no external network services (no cloud storage, message queues, or third-party APIs); the only external library dependency is SixLabors.ImageSharp for in-process image validation and dimension extraction.

### Key Architectural Decisions

- **Service layer abstraction**: `IPhotoService` isolates upload/storage logic from Razor Pages, making it straightforward to swap local disk storage for a cloud provider (e.g., Azure Blob Storage) without touching page models.
- **Transactional consistency**: `PhotoService` deletes the newly written file if the database save fails, preventing orphaned files between disk and database state.
- **Defense-in-depth for mutations**: Public gallery browsing is anonymous, but delete operations require cookie-based admin authentication, with login credentials and the admin password sourced from configuration rather than hard-coded.

## Component Relationships

```mermaid
flowchart LR
    subgraph Presentation["Presentation (Razor Pages)"]
        IndexPage["IndexModel (Index.cshtml)"]
        DetailPage["DetailModel (Detail.cshtml)"]
        LoginPage["LoginModel (Login.cshtml)"]
        PhotoFilePage["PhotoFileModel (PhotoFile.cshtml)"]
    end
    subgraph Business["Business Logic"]
        PhotoSvc["PhotoService"]
        UploadResult["UploadResult (result DTO)"]
    end
    subgraph DataAccess["Data Access"]
        Context["PhotoAlbumContext (DbContext)"]
        PhotoEntity["Photo (entity model)"]
    end
    subgraph Infra["Infrastructure / Cross-cutting"]
        CookieAuth["Cookie Authentication Handler"]
        AuthzMiddleware["Authorization Middleware"]
        StaticFiles["Static File Middleware (Cache-Control)"]
    end

    IndexPage -->|"GetAllPhotosAsync, UploadPhotoAsync"| PhotoSvc
    DetailPage -->|"GetPhotoByIdAsync, DeletePhotoAsync"| PhotoSvc
    PhotoFilePage -->|"GetPhotoByIdAsync"| PhotoSvc
    LoginPage -->|"SignInAsync claims"| CookieAuth
    PhotoSvc -->|"returns"| UploadResult
    PhotoSvc -->|"queries / saves"| Context
    Context -->|"maps"| PhotoEntity
    AuthzMiddleware -.->|"intercepts delete requests"| DetailPage
    CookieAuth -.->|"validates identity"| AuthzMiddleware
    StaticFiles -.->|"serves cached uploads"| PhotoFilePage
```

### Component Inventory

| Component | Layer | Type | Responsibility |
|---|---|---|---|
| IndexModel | Presentation | Razor Page Model | Renders gallery grid, handles photo upload form submission |
| DetailModel | Presentation | Razor Page Model | Displays full-size photo, metadata, navigation, and handles delete (admin-only) |
| LoginModel | Presentation | Razor Page Model | Authenticates admin via configured credentials, issues cookie identity |
| PhotoFileModel | Presentation | Razor Page Model | Serves photo bytes by ID with caching headers |
| PhotoService | Business Logic | Service (IPhotoService impl) | Upload validation, file storage, image dimension extraction, delete with rollback |
| UploadResult | Business Logic | Result DTO | Carries success/failure status and photo details from upload operation |
| PhotoAlbumContext | Data Access | EF Core DbContext | Exposes `Photos` DbSet, configures entity mapping and indexes |
| Photo | Data Access | EF Core Entity | Represents photo metadata (filenames, size, MIME type, dimensions, timestamp) |
| Cookie Authentication Handler | Infrastructure | Middleware/Handler | Issues and validates admin authentication cookies |
| Authorization Middleware | Infrastructure | Middleware | Enforces authenticated/authorized access to state-changing operations |
| Static File Middleware | Infrastructure | Middleware | Serves static assets with 1-hour cache-control headers |
