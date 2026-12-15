# Core Business Workflows

PhotoAlbum lets users browse a shared photo gallery, upload new photos, and lets an authenticated administrator remove photos they no longer want kept in the album.

## Domain Entities

| Entity | Service / Bounded Context | Description | Key Relationships |
|---|---|---|---|
| Photo | Photo Album (single monolith) | A single uploaded image with its original and stored identity, descriptive metadata, and display dimensions. The core aggregate of the application. | Standalone aggregate root; no child entities. Referenced by ID from gallery, detail, and file-serving workflows. |
| UploadResult | Photo Album (single monolith) | Transient, non-persisted transfer object representing the outcome of a single file upload attempt (success/failure, assigned Photo, or user-facing error). | Produced by the upload workflow for each submitted file; references a `Photo` by ID on success. |
| Admin Identity (claims principal) | Photo Album (single monolith) | Represents the single administrative identity allowed to perform destructive actions. Not a persisted entity — derived from configured credentials and materialized as an authentication cookie/claims principal. | Gatekeeper for the "delete photo" workflow; not stored in the database. |

## Service-to-Domain Mapping

PhotoAlbum is a single-service ASP.NET Core Razor Pages monolith; there are no separate backend services or inter-service network calls. One process owns the entire domain.

| Service | Domain Context | Owned Entities | External Dependencies |
|---|---|---|---|
| PhotoAlbum web app | Photo Gallery Management | Photo, UploadResult, Admin Identity | SQL Server (via EF Core) for Photo metadata; local filesystem (`wwwroot/uploads`) for binary image content; SixLabors.ImageSharp for in-process image decoding/validation |

## Primary Workflows

### Workflow 1: Browse Gallery and View Photo Detail

- Entry point: `GET /Index` (`IndexModel.OnGetAsync`) loads all photos via `IPhotoService.GetAllPhotosAsync`, ordered newest-first, for the gallery grid.
- A visitor selects a photo, navigating to `GET /Detail?id={id}` (`DetailModel.OnGetAsync`).
- The handler re-fetches the full photo list, locates the requested photo by ID, and returns `NotFound` if it does not exist.
- Previous/next photo IDs are computed from the chronologically ordered list to support in-page navigation between photos.
- The photo binary itself is not embedded in the page; the browser separately requests `GET /PhotoFile?id={id}` (`PhotoFileModel.OnGetAsync`), which loads photo metadata, resolves the on-disk file by stripping any path information from the stored relative path (defense against path traversal), reads the bytes, and returns them with the content type recorded in the database plus long-lived cache headers (`Cache-Control: public,max-age=31536000`, `ETag`).
- No authentication is required for browsing, viewing detail, or retrieving the photo file — these are intentionally public, read-only operations.

### Workflow 2: Upload Photo(s)

- Entry point: `POST /Index?handler=Upload` (`IndexModel.OnPostUploadAsync`), which accepts one or more files from a multipart form submission (limited to 10MB per request by `FormOptions`).
- For each file, `PhotoService.UploadPhotoAsync` runs the following business rules in order:
  1. **Size check** — reject if `file.Length` exceeds the configured `FileUpload:MaxFileSizeBytes` (default 10MB).
  2. **Non-empty check** — reject zero-length files.
  3. **Content-based format detection** — the file's true image format is sniffed from its binary content via ImageSharp (`Image.IdentifyAsync`), never trusted from the client-supplied Content-Type header or the user-supplied file name. Decoding failure fails the upload closed.
  4. **Allow-list enforcement** — the detected format's canonical extension must be one of `jpg/jpeg/png/gif/webp`; anything else (including disguised HTML/SVG) is rejected.
  5. **Safe storage naming** — a new GUID-based file name with the *detected* extension is generated, decoupling stored file identity from the attacker-controlled original file name.
  6. File bytes are written to the configured upload directory; dimensions (width/height) captured during format detection are retained.
  7. A `Photo` row is inserted via EF Core. If the database save fails, the just-written file is deleted to avoid orphaned files (transactional consistency between filesystem and database).
- Each file produces an `UploadResult` (success + photo summary, or failure + user-friendly error message); the page handler aggregates all results and returns a JSON payload listing `uploadedPhotos` and `failedUploads` so the client can report partial success across a multi-file upload.
- This workflow does not require authentication — any visitor can upload.

### Workflow 3: Admin Login

- Entry point: `GET/POST /Login` (`LoginModel`).
- Credentials are never hard-coded: the admin username/password are read from configuration (`Admin:Username`, `Admin:Password`), typically sourced from environment variables or secrets.
- The workflow fails closed if no admin password is configured, rejecting all login attempts.
- Username comparison is a plain equality check; password comparison uses a fixed-time comparison (`CryptographicOperations.FixedTimeEquals`) to resist timing attacks.
- On success, a cookie-based claims identity (`Name` + `Admin` role) is issued via `HttpContext.SignInAsync`, and the user is redirected either to a validated local `ReturnUrl` (checked with `Url.IsLocalUrl` to prevent open-redirect) or to the gallery.

### Workflow 4: Delete Photo (Authenticated)

- Entry point: `POST /Detail?handler=Delete` (`DetailModel.OnPostDeleteAsync`), invoked from the photo detail page.
- Business rule / authorization gate: the request is rejected with a `Challenge()` (redirect to login) unless `User.Identity.IsAuthenticated` is true — deletion is restricted to the authenticated admin identity established by Workflow 3.
- On successful authorization, `PhotoService.DeletePhotoAsync` loads the `Photo` by ID, deletes the on-disk file (logging but tolerating failures so an orphaned DB row doesn't block cleanup), then removes the database row and saves changes.
- On failure, the deletion error is surfaced via `TempData["Error"]` and the admin is redirected back to the photo's detail page; on success, the admin is redirected to the gallery index.

## Cross-Service Data Flows

PhotoAlbum has no microservice topology, API gateway, or inter-service network calls — all workflows execute within a single ASP.NET Core process against one SQL Server database and one local filesystem directory. The closest analogue to "data composition" is the two-step client flow where the gallery/detail pages first fetch photo metadata from the database (via `IPhotoService`) and the browser then separately requests the binary content from `/PhotoFile`, which re-resolves the same `Photo` row to locate the file on disk. There is no fallback/circuit-breaker behavior because there are no remote service dependencies; if the database or filesystem is unavailable, the relevant handler logs the error and returns `NotFound`/HTTP 500 rather than degrading gracefully.

## Business Workflow Sequence

```mermaid
sequenceDiagram
    participant Visitor
    participant Browser
    participant IndexPage as "Index Page"
    participant DetailPage as "Detail Page"
    participant PhotoFilePage as "PhotoFile Endpoint"
    participant LoginPage as "Login Page"
    participant PhotoSvc as "PhotoService"
    participant ImageLib as "ImageSharp (format detection)"
    participant DB as "SQL Server (Photos)"
    participant FS as "Local Filesystem (uploads)"

    Visitor->>IndexPage: Upload photo file(s)
    IndexPage->>PhotoSvc: UploadPhotoAsync(file)
    PhotoSvc->>PhotoSvc: Validate size and non-empty
    PhotoSvc->>ImageLib: Detect real image format from content
    alt Valid, allow-listed image format
        ImageLib-->>PhotoSvc: Format + dimensions
        PhotoSvc->>FS: Save file as GUID-named safe file
        PhotoSvc->>DB: Insert Photo metadata
        alt Database save succeeds
            DB-->>PhotoSvc: Photo saved
            PhotoSvc-->>IndexPage: UploadResult(success)
        else Database save fails
            PhotoSvc->>FS: Rollback - delete saved file
            PhotoSvc-->>IndexPage: UploadResult(failure)
        end
    else Unsupported or undecodable format
        ImageLib-->>PhotoSvc: Decode failure
        PhotoSvc-->>IndexPage: UploadResult(rejected)
    end
    IndexPage-->>Browser: JSON (uploadedPhotos, failedUploads)

    Visitor->>DetailPage: View photo detail
    DetailPage->>PhotoSvc: GetAllPhotosAsync (locate by id, prev/next)
    PhotoSvc->>DB: Query Photos ordered by UploadedAt
    DB-->>PhotoSvc: Photo list
    PhotoSvc-->>DetailPage: Photo + navigation ids
    DetailPage-->>Browser: Detail page markup
    Browser->>PhotoFilePage: GET photo bytes by id
    PhotoFilePage->>PhotoSvc: GetPhotoByIdAsync(id)
    PhotoSvc->>DB: Find photo
    DB-->>PhotoSvc: Photo metadata
    PhotoFilePage->>FS: Read file bytes (sanitized file name)
    FS-->>PhotoFilePage: Image bytes
    PhotoFilePage-->>Browser: Image with cache headers

    Visitor->>LoginPage: Submit admin credentials
    LoginPage->>LoginPage: Fixed-time compare against configured Admin credentials
    alt Credentials valid
        LoginPage-->>Visitor: Issue auth cookie, redirect to Index
    else Credentials invalid or not configured
        LoginPage-->>Visitor: Show error, stay on Login
    end

    Visitor->>DetailPage: Request delete photo
    alt Authenticated as Admin
        DetailPage->>PhotoSvc: DeletePhotoAsync(id)
        PhotoSvc->>FS: Delete file (best effort)
        PhotoSvc->>DB: Remove Photo row
        DetailPage-->>Visitor: Redirect to Index
    else Not authenticated
        DetailPage-->>Visitor: Challenge - redirect to Login
    end
```

## Business Rules & Decision Logic

**Validation rules**
- Upload size must not exceed `FileUpload:MaxFileSizeBytes` (default 10MB); zero-length files are rejected.
- True image format is detected from file content (never from client-supplied Content-Type or file name) and must resolve to one of `jpg/jpeg/png/gif/webp`; undecodable or disguised files (e.g., HTML/SVG posing as images) are rejected (mitigates CWE-434 unrestricted upload and stored-XSS risks).
- Stored file names are always a freshly generated GUID plus the detected-safe extension, decoupling storage identity from attacker-controlled input.
- `Photo.OriginalFileName`, `StoredFileName`, `FilePath`, `MimeType` have max-length constraints; `FileSize` must be positive — enforced via data annotations on the `Photo` model.
- Login `ReturnUrl` is validated with `Url.IsLocalUrl` before redirecting, preventing open-redirect attacks.

**Decision logic / state transitions**
- Upload outcome branches into success (Photo persisted, metadata returned) vs. rejection (size/empty/format) vs. database-failure (file written then rolled back) — there is no intermediate/pending state; a photo either exists fully (DB row + file) or not at all.
- Delete requires `User.Identity.IsAuthenticated`; unauthenticated attempts are challenged (redirected to Login) rather than silently failing (CWE-306 mitigation).
- Admin login fails closed if no `Admin:Password` is configured, and compares credentials using constant-time equality to prevent timing side-channels.

**Business constraints**
- Only one administrative identity is supported (single configured username/password), reflecting the app's single-admin demo scope.
- Photo ordering for both the gallery and prev/next navigation is always descending by `UploadedAt` (newest first).

**Computed values**
- Image `Width`/`Height` are derived during upload from ImageSharp's content-based format identification, not supplied by the client.
- Previous/Next photo IDs on the Detail page are computed on each request from the current full, sorted photo list rather than stored.

**Transactions / data integrity**
- Upload: file write and DB insert are coordinated manually — a DB save failure triggers deletion of the just-written file to avoid orphaned files on disk.
- Delete: file removal is best-effort (logged, not fatal) so a filesystem error does not block removing the database record; this means orphaned files can occur if deletion partially fails, but the authoritative gallery listing (DB) stays consistent.

**Error handling / audit**
- All service operations wrap exceptions with structured logging (`ILogger`) including contextual identifiers (photo ID, file name) before rethrowing or returning user-safe error messages.
- Successful uploads and deletions are logged at `Information` level; validation rejections and recoverable errors at `Warning`; unexpected/database errors at `Error`.

**Authorization**
- Gallery browsing, photo detail viewing, and file retrieval are anonymous/public.
- Photo deletion is the only authorization-gated action, restricted to the cookie-authenticated Admin identity established via the Login workflow.
