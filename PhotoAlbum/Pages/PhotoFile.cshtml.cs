using Azure;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PhotoAlbum.Services;

namespace PhotoAlbum.Pages;

/// <summary>
/// Page model for serving photo files with indirect access.
/// Photo content is read from Azure Blob Storage (the 'photos' container).
/// </summary>
public class PhotoFileModel : PageModel
{
    private readonly IPhotoService _photoService;
    private readonly BlobContainerClient _containerClient;
    private readonly ILogger<PhotoFileModel> _logger;

    /// <summary>
    /// Initializes a new instance of the PhotoFileModel class
    /// </summary>
    /// <param name="photoService">Service for photo operations</param>
    /// <param name="containerClient">Azure Blob Storage container client for the 'photos' container</param>
    /// <param name="logger">Logger instance</param>
    public PhotoFileModel(IPhotoService photoService, BlobContainerClient containerClient, ILogger<PhotoFileModel> logger)
    {
        _photoService = photoService;
        _containerClient = containerClient;
        _logger = logger;
    }

    /// <summary>
    /// Serves a photo file by ID
    /// </summary>
    /// <param name="id">The ID of the photo to serve</param>
    /// <returns>File result with the photo, or NotFound if photo doesn't exist</returns>
    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id == null)
        {
            _logger.LogWarning("Photo file request with null ID");
            return NotFound();
        }

        try
        {
            var photo = await _photoService.GetPhotoByIdAsync(id.Value);

            if (photo == null)
            {
                _logger.LogWarning("Photo with ID {PhotoId} not found", id);
                return NotFound();
            }

            // The photo content is stored as a blob named photo.StoredFileName
            // in the Azure Blob Storage 'photos' container.
            var blobClient = _containerClient.GetBlobClient(photo.StoredFileName);

            byte[] fileBytes;
            try
            {
                // DownloadContentAsync buffers the full blob into memory as BinaryData
                // (unlike DownloadStreamingAsync, there is no open network stream to dispose).
                var download = await blobClient.DownloadContentAsync();
                fileBytes = download.Value.Content.ToArray();
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                _logger.LogError(ex, "Blob not found for photo ID {PhotoId} ({BlobName})", id, photo.StoredFileName);
                return NotFound();
            }

            _logger.LogDebug("Serving photo ID {PhotoId} ({FileName}, {FileSize} bytes)",
                id, photo.OriginalFileName, fileBytes.Length);

            // Return the file with appropriate content type and enable caching
            Response.Headers.CacheControl = "public,max-age=31536000"; // Cache for 1 year
            Response.Headers.ETag = $"\"{photo.Id}-{photo.UploadedAt.Ticks}\"";

            return File(fileBytes, photo.MimeType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error serving photo with ID {PhotoId}", id);
            return StatusCode(500);
        }
    }
}
