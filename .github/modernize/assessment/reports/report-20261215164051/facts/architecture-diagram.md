# Architecture Diagram

PhotoAlbum is an ASP.NET Core 9 Razor Pages application that manages photo metadata in SQL Server and stores image files on local disk.

## Application Architecture

```mermaid
flowchart TD
    subgraph Client["Client Layer"]
        Browser["Web Browser"]
    end

    subgraph App["Application Layer - ASP.NET Core 9 Razor Pages"]
        Razor["Razor Pages"]
        Login["Cookie Authentication"]
        Middleware["HTTPS, Routing, Static Files and HSTS"]
        Service["IPhotoService and PhotoService"]
        Image["ImageSharp Image Processing"]
    end

    subgraph Data["Data Layer"]
        EF["Entity Framework Core 9"]
        Context["PhotoAlbumContext"]
        DB[("SQL Server LocalDB")]
    end

    subgraph Storage["Local Infrastructure"]
        Config["Application Configuration"]
        Uploads[("wwwroot/uploads Files")]
    end

    Browser -->|"HTTP and HTTPS requests"| Razor
    Razor -->|"authentication and authorization"| Login
    Middleware -.->|"cross-cutting pipeline"| Razor
    Razor -->|"photo operations"| Service
    Service -->|"content validation and dimensions"| Image
    Service -->|"EF LINQ and migrations"| Context
    Context -->|"SQL operations"| EF
    EF -->|"SQL queries"| DB
    Service -->|"write, read and delete image files"| Uploads
    Config -->|"limits, MIME types and storage path"| Service
    Config -->|"connection string and admin credentials"| App
```

### Technology Stack Summary

| Layer | Technology | Version | Purpose |
|---|---|---|---|
| Presentation | ASP.NET Core Razor Pages | 9.0 | Server-rendered pages and JSON upload responses |
| Security | ASP.NET Core cookie authentication | 9.0 | Protects photo deletion operations |
| Business Logic | IPhotoService / PhotoService | Application component | Upload validation, image metadata, retrieval and deletion |
| Image Processing | SixLabors.ImageSharp | 3.1.11 | Detects and validates real raster image content |
| Data Access | Entity Framework Core | 9.0.9 | ORM, DbContext mapping and migrations |
| Data Access | Microsoft SQL Server provider | 9.0.9 | SQL Server connectivity |
| Data Storage | SQL Server LocalDB | Configured externally | Stores photo metadata |
| File Storage | Local filesystem | Runtime-provided | Stores image bytes under wwwroot/uploads |

### Data Storage & External Services

The application uses SQL Server LocalDB through Entity Framework Core for photo metadata and the local filesystem under `wwwroot/uploads` for image bytes. There are no declared message brokers, caches, cloud services, or external HTTP APIs. Configuration supplies the database connection string, upload limits, allowed MIME types, upload path, logging levels, and optional admin credentials.

### Key Architectural Decisions

- The service layer abstracts photo operations behind `IPhotoService`, with scoped dependency injection.
- `PhotoService` maintains transactional consistency by deleting a newly written file if database metadata persistence fails.
- Upload validation detects real image content with ImageSharp rather than trusting the client file name or MIME type.

## Component Relationships

```mermaid
flowchart LR
    subgraph Presentation["Presentation"]
        Index["Index Razor Page"]
        Detail["Detail Razor Page"]
        PhotoFile["PhotoFile Razor Page"]
        Login["Login Razor Page"]
    end

    subgraph Security["Cross-cutting Security"]
        Cookies["Cookie Authentication"]
        Authorization["Authorization Pipeline"]
    end

    subgraph Business["Business Logic"]
        IPhoto["IPhotoService"]
        PhotoService["PhotoService"]
    end

    subgraph Data["Data Access"]
        Context["PhotoAlbumContext"]
        PhotoEntity["Photo Entity"]
    end

    subgraph Infrastructure["Infrastructure"]
        ImageSharp["ImageSharp"]
        Disk[("Upload Directory")]
        SQL[("SQL Server")]
        Logger["Logging"]
        Config["Configuration"]
    end

    Index -->|"lists and uploads"| IPhoto
    Detail -->|"loads and deletes"| IPhoto
    PhotoFile -->|"loads metadata and serves file"| IPhoto
    Login -->|"sign-in cookie"| Cookies
    Cookies -.->|"protects"| Detail
    Authorization -.->|"authorization pipeline"| Presentation
    IPhoto -.->|"implemented by"| PhotoService
    PhotoService -->|"EF operations"| Context
    Context -->|"maps"| PhotoEntity
    Context -->|"queries"| SQL
    PhotoService -->|"detects and validates"| ImageSharp
    PhotoService -->|"creates and removes"| Disk
    PhotoService -->|"diagnostics"| Logger
    Config -->|"upload settings"| PhotoService
    Config -->|"authentication settings"| Login
```

### Component Inventory

| Component | Layer | Type | Responsibility |
|---|---|---|---|
| Index | Presentation | Razor Page model | Lists photos and handles multi-file upload requests |
| Detail | Presentation | Razor Page model | Displays photo details and authorized deletion |
| PhotoFile | Presentation | Razor Page model | Resolves photo metadata and serves bytes from disk |
| Login | Presentation | Razor Page model | Performs admin cookie authentication |
| Cookie Authentication | Security | ASP.NET Core middleware | Maintains authenticated user identity |
| IPhotoService | Business Logic | Service interface | Defines photo retrieval, upload and deletion operations |
| PhotoService | Business Logic | Scoped service | Validates images, manages files, metadata and diagnostics |
| PhotoAlbumContext | Data Access | EF Core DbContext | Provides Photos collection and database mapping |
| Photo | Data Access | Entity | Represents photo metadata and image dimensions |
| ImageSharp | Infrastructure | Image library | Decodes images and determines format and dimensions |
| Upload Directory | Infrastructure | Local storage | Persists GUID-named image files |
| SQL Server | Infrastructure | Relational database | Stores photo entity records |
