# Architecture Diagram

PhotoAlbum is an ASP.NET Core Razor Pages application for browsing and managing photos. It stores photo metadata in SQL Server and image files on the local filesystem.

## Application Architecture

```mermaid
flowchart TD
    subgraph Client["Client Layer"]
        Browser["Web Browser"]
    end
    subgraph App["Application Layer - ASP.NET Core 9.0"]
        Pages["Razor Pages"]
        Auth["Cookie Authentication and Authorization"]
        Service["Photo Service"]
        Image["ImageSharp 3.1.11"]
    end
    subgraph Data["Data Layer"]
        EF["Entity Framework Core 9.0.9"]
        DB[("SQL Server LocalDB - PhotoAlbumDb")]
        Files[("Local Upload Directory")]
    end

    Browser -->|"HTTP requests"| Pages
    Pages -->|"authentication checks"| Auth
    Pages -->|"photo operations"| Service
    Service -->|"image identification"| Image
    Service -->|"metadata queries and updates"| EF
    EF -->|"SQL operations"| DB
    Service -->|"save and delete image files"| Files
    Pages -->|"serve static assets"| Browser
```

### Technology Stack Summary

| Layer | Technology | Version | Purpose |
|---|---|---|---|
| Presentation | ASP.NET Core Razor Pages | 9.0 | Server-rendered gallery, detail, login, and photo-file endpoints |
| Application | .NET | 9.0 | Application runtime and hosting |
| Business Logic | PhotoService with dependency injection | — | Photo upload, retrieval, validation, and deletion |
| Image Processing | SixLabors.ImageSharp | 3.1.11 | Identify image content, format, and dimensions |
| Data Access | Entity Framework Core SQL Server provider | 9.0.9 | Persist and query photo metadata |
| Database | SQL Server LocalDB | Version not specified | Store photo metadata in PhotoAlbumDb |
| File Storage | Local filesystem | — | Store image files under wwwroot/uploads |
| Authentication | ASP.NET Core cookie authentication | 9.0 | Authenticate users for protected operations |

### Data Storage & External Services

Photo records and metadata are stored in SQL Server LocalDB through Entity Framework Core. Image content is stored on the local filesystem in `wwwroot/uploads`; the database contains each image's stored filename and metadata. No external APIs, caches, or message brokers were identified.

### Key Architectural Decisions

- Razor Page handlers use the `IPhotoService` abstraction to keep photo workflows separate from presentation.
- Metadata uses EF Core while image bytes use local filesystem storage.
- Cookie authentication and authorization protect destructive photo operations.

## Component Relationships

```mermaid
flowchart LR
    subgraph Presentation["Presentation"]
        Index["Index Razor Page"]
        Detail["Detail Razor Page"]
        PhotoFile["PhotoFile Razor Page"]
        Login["Login Razor Page"]
    end
    subgraph Business["Business Logic"]
        PhotoSvc["PhotoService"]
        PhotoInterface["IPhotoService"]
    end
    subgraph DataAccess["Data Access"]
        Context["PhotoAlbumContext"]
        Photo["Photo Entity"]
    end
    subgraph Infrastructure["Infrastructure"]
        Pipeline["ASP.NET Core Middleware"]
        Auth["Cookie Authentication"]
        ImageSharp["ImageSharp"]
        LocalFiles["Local Upload Directory"]
        SqlServer["SQL Server LocalDB"]
    end

    Index -->|"uses"| PhotoInterface
    Detail -->|"uses"| PhotoInterface
    PhotoFile -->|"uses"| PhotoInterface
    PhotoSvc -.->|"implements"| PhotoInterface
    PhotoSvc -->|"queries and persists"| Context
    Context -->|"maps"| Photo
    Context -->|"database operations"| SqlServer
    PhotoSvc -->|"identifies image content"| ImageSharp
    PhotoSvc -->|"writes and deletes"| LocalFiles
    PhotoFile -->|"reads image bytes"| LocalFiles
    Pipeline -.->|"routes requests through"| Presentation
    Pipeline -->|"authenticates and authorizes"| Auth
    Auth -.->|"protects delete operation"| Detail
```

### Component Inventory

| Component | Layer | Type | Responsibility |
|---|---|---|---|
| Index Razor Page | Presentation | Razor Page | Displays the gallery and handles photo uploads |
| Detail Razor Page | Presentation | Razor Page | Displays an individual photo and handles authenticated deletion |
| PhotoFile Razor Page | Presentation | Razor Page | Retrieves and returns stored photo bytes |
| Login Razor Page | Presentation | Razor Page | Provides the sign-in endpoint |
| PhotoService | Business Logic | Service | Validates, stores, retrieves, and deletes photos |
| IPhotoService | Business Logic | Service interface | Abstracts photo operations for page handlers |
| PhotoAlbumContext | Data Access | EF Core DbContext | Defines photo metadata persistence and model configuration |
| Photo | Data Access | Entity | Represents photo metadata persisted in the database |
| ASP.NET Core Middleware | Infrastructure | Request pipeline | Handles routing, static assets, HTTPS, and authentication middleware |
| Cookie Authentication | Infrastructure | Authentication service | Authenticates users and enables authorization checks |
| ImageSharp | Infrastructure | Image processing library | Detects image format and extracts dimensions |
| Local Upload Directory | Infrastructure | Filesystem storage | Holds uploaded image files |
| SQL Server LocalDB | Infrastructure | Relational database | Stores photo metadata |
