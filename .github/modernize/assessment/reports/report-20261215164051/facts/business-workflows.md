# Core Business Workflows

PhotoAlbum enables users to build a visual gallery by uploading and viewing photos, with administrator-only removal of existing images. The application manages photo assets as a single-domain gallery with local file storage and database metadata.

## Domain Entities

| Entity | Service / Bounded Context | Description | Key Relationships |
|---|---|---|---|
| Photo | PhotoAlbum / Gallery Asset Management | Represents an uploaded image and the metadata used to display, identify, and manage it | One stored photo file corresponds to one `Photo` metadata record; no domain relationships to other entities are defined |
| UploadResult | PhotoAlbum / Gallery Asset Management | Represents the outcome of an individual upload operation for a caller | Transient result associated with a submitted file and, on success, a resulting `Photo` |
| Administrator session | PhotoAlbum / Administration | Represents an authenticated administrator after successful login | Uses the same application session/cookie context to authorize the delete workflow |

## Service-to-Domain Mapping

| Service | Domain Context | Owned Entities | External Dependencies |
|---|---|---|---|
| IndexModel / Razor Page | Gallery Presentation | Upload and gallery state | `IPhotoService` |
| DetailModel / Razor Page | Gallery Presentation and Administration | Photo detail, navigation, delete request | `IPhotoService`, authenticated user principal |
| PhotoFileModel / Razor Page | Photo Delivery | Delivered photo file | `IPhotoService`, local filesystem |
| LoginModel / Razor Page | Administration | Administrator credentials and session | ASP.NET Core cookie authentication, configuration |
| `PhotoService` | Gallery Asset Management | `Photo`, `UploadResult` | EF Core SQL Server context, local upload directory, ImageSharp |

## Primary Workflows

### Workflow 1: Upload one or more photos

Entry point: `POST /Index?handler=Upload`.

1. The browser submits one or more multipart files with an antiforgery token.
2. The page handler rejects an empty submission and otherwise processes each file independently.
3. `PhotoService` applies size and content validation, then detects the true raster format rather than trusting the filename or supplied MIME type.
4. A GUID-based stored name and safe canonical extension are selected.
5. The image is written to the local upload directory.
6. Photo metadata is persisted; after success the handler reloads photo metadata and returns a JSON summary.
7. If metadata persistence fails, the saved file is deleted as compensation. Individual failures are reported while other files may succeed.

Business rules involved: only JPEG, PNG, GIF, and WebP images are allowed; each file is at most 10 MB; an empty file is rejected; successful uploads receive a UTC timestamp and detected dimensions.

### Workflow 2: Browse and navigate the gallery

Entry point: `GET /`.

1. The index page asks `PhotoService` for all photos.
2. The service returns photos newest-first.
3. Each gallery card links to detail and indirect photo-file routes.
4. On detail access, the application loads the complete ordered list and identifies adjacent photos for previous/next navigation.
5. Missing IDs, nonexistent photos, and data-access failures return not-found behavior.

Business rules involved: chronological newest-first presentation, relative navigation between neighboring gallery records, and user-facing metadata/dimension display.

### Workflow 3: Serve a photo asset

Entry point: `GET /photo/{id}`.

1. The route resolves photo metadata by ID.
2. The application resolves the corresponding local file and reads it.
3. The stored MIME type is returned with long-lived cache control and an ETag derived from ID and upload timestamp.
4. Missing metadata or files produce not-found behavior; read failures produce a server error.

Business rules involved: clients receive a public cacheable representation, and an indirect ID-based route is used instead of exposing the stored filename.

### Workflow 4: Delete a photo

Entry point: `POST /Detail/{id}?handler=Delete`.

1. The delete page verifies that the caller is authenticated.
2. Anonymous callers are challenged and redirected to login.
3. An authenticated caller requests deletion for the selected photo.
4. The service removes the local file if present, then removes the database record.
5. Local file removal failure does not stop database deletion; database or other processing failure produces an error and redirects to detail.

Business rules involved: destructive deletion requires authentication, success redirects to the gallery, and file cleanup is best-effort.

### Workflow 5: Sign in an administrator

Entry point: `GET /Login` and `POST /Login`.

1. The visitor enters credentials.
2. The application fails closed when no administrator password is configured.
3. Username and password are checked; password comparison is performed in fixed-time form.
4. Success creates a cookie with the administrator name and role.
5. The application redirects to a validated local return URL or the gallery.

Business rules involved: valid credentials are required for cookie sign-in, and external return URLs are rejected.

## Cross-Service Data Flows

There are no cross-service or gateway aggregation flows. The application is a single ASP.NET Core deployment and its only persistence dependencies are SQL Server and the local filesystem. For an upload, file bytes and metadata briefly span the local filesystem and SQL Server; a database failure compensates by deleting the newly written file. For browsing and detail workflows, EF Core supplies ordered or individual photo metadata, while `PhotoFile` independently resolves the same record and reads the corresponding file.

## Business Workflow Sequence

```mermaid
sequenceDiagram
    participant User
    participant Gallery as "Gallery Page"
    participant Service as "PhotoService"
    participant Disk as "Local Upload Store"
    participant DB as "SQL Server"

    User->>Gallery: Submit one or more photos
    Gallery->>Gallery: Verify submission
    alt No files
        Gallery-->>User: Request rejected
    else Files submitted
        loop Each photo
            Gallery->>Service: Validate and store image
            Service->>Service: Check size and detected format
            alt Unsupported, empty, or oversized
                Service-->>Gallery: Explain rejection
            else Supported image
                Service->>Disk: Write GUID named file
                Disk-->>Service: File written
                Service->>DB: Persist photo metadata
                alt Metadata persisted
                    DB-->>Service: Photo created
                    Service-->>Gallery: Upload succeeded
                else Metadata persistence fails
                    Service->>Disk: Remove newly written file
                    Disk-->>Service: Rollback complete
                    Service-->>Gallery: Upload failed
                end
            end
        end
        Gallery-->>User: Summary of successful and failed uploads
    end
```

## Business Rules & Decision Logic

- **Supported formats:** Content-detected JPEG, PNG, GIF, and WebP formats are accepted; MIME type and filename are not trusted.
- **Size constraints:** Each file must be greater than zero bytes and no larger than 10 MB. The configured multipart limits also allow 10 MB.
- **Unique storage identity:** Stored filenames use a new GUID plus the detected safe file extension.
- **Chronology:** Gallery listings and navigation are based on descending UTC upload time.
- **Upload integrity:** Database save failure compensates by deleting the local file.
- **Delete integrity:** The local file is deleted first if present, while database deletion proceeds even if file cleanup fails.
- **Navigation:** A newer and older neighbor may be calculated for the selected photo.
- **Authentication:** Only delete is manually restricted to an authenticated principal; gallery browse, detail, photo delivery, and upload are public.
- **Login:** Username must match the configured administrator name and password must match the configured password. A missing password fails closed. Fixed-time comparison is used for password checks.
- **Transactions:** EF Core save operations form the persistence boundary; no saga, distributed transaction, or eventual-consistency workflow exists.
- **Error handling:** Rejections and failures are logged and converted to page, JSON, or redirect outcomes. No audit trail beyond application logs is implemented.
- **Authorization:** The cookie carries an `Admin` role claim, but delete uses authentication status rather than an explicit role or authorization policy.
