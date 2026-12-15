# Core Business Workflows

PhotoAlbum lets visitors browse a shared photo gallery and submit images for storage and display. An administrator can sign in to remove a photo; photo metadata and image files are managed together by the application.

## Domain Entities

| Entity | Service / Bounded Context | Description | Key Relationships |
|---|---|---|---|
| Photo | PhotoAlbum / Gallery Management | A gallery item representing an uploaded image and the information needed to display, retrieve, and remove it. | A photo's metadata identifies its separately stored image file; no relationships to other domain entities were found. |
| UploadResult | PhotoAlbum / Gallery Management | Outcome of processing one submitted file, including success or failure information used by the gallery page. | Returned by the photo-management service; not persisted as a domain entity. |

## Service-to-Domain Mapping

| Service | Domain Context | Owned Entities | External Dependencies |
|---|---|---|---|
| PhotoAlbum | Gallery Management | Photo metadata and upload outcomes | SQL Server for metadata; local uploads directory for image content; cookie authentication for administrator sign-in. |

The project has one application service boundary and no inter-service communication. The application service is the source of truth for photo metadata and coordinates the corresponding file-system operations.

## Primary Workflows

### Workflow 1: Browse, upload, and view gallery photos

1. A visitor opens the gallery. The page asks the photo service for all photos, ordered newest first, and renders the list. If the read fails, the page logs the error and displays an empty list.
2. The visitor submits one or more files. If the submission contains no files, the page returns an error. Otherwise, each file is processed independently and the response separates successful uploads from failures.
3. The photo service checks size and content-based image validity. It derives a safe extension from the decoded image format, creates a generated filename, and writes the image to local storage.
4. The service creates metadata and saves it to the database. If the database save fails, it attempts to remove the already-written image as compensation.
5. After a successful save, the page reloads the gallery data to build the successful-upload response. Visitors can open a photo's detail view or request its image file; missing records or missing files produce a not-found result.

### Workflow 2: Administrator removes a photo

1. An administrator submits a deletion request from a photo detail view. An unauthenticated caller is challenged to sign in.
2. The photo service finds the metadata record. If the record does not exist, deletion returns false.
3. The service attempts to delete the local file, then removes the metadata record and saves the database change. The file deletion is best-effort; metadata deletion continues if file deletion fails.
4. A successful operation redirects to the gallery. If an exception occurs, the page logs the error and returns to the detail view with a failure message.

### Workflow 3: Administrator signs in

The sign-in page compares the submitted username and password against configuration. The username defaults to `admin`; if no admin password is configured, sign-in fails closed. A successful match issues an authenticated cookie identity with the Admin role and redirects to a safe local return URL or the gallery.

## Cross-Service Data Flows

No cross-service calls, event flows, gateway aggregation, or service-to-service fallbacks were found. Within the single application, photo metadata is stored in SQL Server while image content is stored in the local uploads directory; the photo service coordinates both. A successful gallery upload response is composed by re-reading the photo list and selecting the newly persisted record. Azure Blob settings are present in deployment configuration, but no Blob Storage usage was identified in the application code.

## Business Workflow Sequence

```mermaid
sequenceDiagram
    actor Visitor
    participant Gallery as "Gallery Page"
    participant Service as "Photo Service"
    participant Decoder as "Image Decoder"
    participant Files as "Local File Storage"
    participant Database as "Photo Database"

    Visitor->>Gallery: Submit photo files
    Gallery->>Gallery: Check that at least one file was submitted
    alt No files submitted
        Gallery-->>Visitor: Return no-files error
    else Files submitted
        loop Each submitted file
            Gallery->>Service: Process one file
            Service->>Service: Check configured size limit
            Service->>Decoder: Identify and decode image content
            alt Size or image validation fails
                Service-->>Gallery: Return per-file failure
            else Valid supported image
                Service->>Files: Write generated safe filename
                alt File write fails
                    Service-->>Gallery: Return storage failure
                else File written
                    Service->>Database: Save photo metadata
                    alt Database save fails
                        Service->>Files: Attempt compensating file deletion
                        Service-->>Gallery: Return metadata save failure
                    else Database save succeeds
                        Service-->>Gallery: Return successful photo identifier
                    end
                end
            end
        end
        Gallery->>Service: Reload photos for upload response
        Service->>Database: Read photos ordered newest first
        Database-->>Service: Return photo metadata
        Service-->>Gallery: Return gallery records
        Gallery-->>Visitor: Return successes and per-file failures
    end
```

## Business Rules & Decision Logic

### Validation and business constraints

- Upload size is limited by `FileUpload:MaxFileSizeBytes` (10 MiB by default); empty files are rejected.
- Image format is determined from file content, not the client-supplied MIME type or filename. Only supported raster formats (JPEG, PNG, GIF, and WebP) are accepted.
- A generated filename uses the detected format extension; the original filename is reduced to its basename for metadata.
- Photo metadata requires the configured non-null fields and enforces maximum lengths; file size must be positive. Width and height may be absent.
- Each file in a multi-file request is handled independently. `FileUpload:MaxFilesPerUpload` and the configured allowed-MIME-type list exist in configuration, but no application enforcement of those settings was found.
- Upload timestamps are recorded in UTC, and gallery ordering is newest first.

### State transitions and decisions

- Photo lifecycle is represented by presence or absence of its metadata and local file; no explicit status state machine was found.
- Upload outcomes branch on input presence, size, detected image validity/format, file-write success, and metadata-save success.
- A successful login creates an authenticated cookie identity. A missing configured password prevents authentication.
- The delete page handler requires an authenticated identity; although successful login assigns an Admin role, the handler does not explicitly check that role.

### Transactions, failures, and audit

- EF Core database saves provide the database transaction boundary; no explicit transaction or distributed transaction spans the database and file system.
- If upload metadata persistence fails, the service attempts to delete the image file. If that cleanup also fails, an orphaned file may remain.
- Deletion removes the file before saving the database deletion. If the database save then fails, metadata may remain without its image file. Conversely, a file deletion failure is logged and metadata deletion continues.
- Listing failures are logged and result in an empty gallery; photo detail read failures are logged and treated as not found. File-serving failures are logged and return an error response.
- Operational logging records upload, deletion, and failure events; no persistent audit trail or change-history mechanism was found.

