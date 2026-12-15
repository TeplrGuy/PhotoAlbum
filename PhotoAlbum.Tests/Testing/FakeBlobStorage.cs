using System.Collections.Concurrent;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Moq;

namespace PhotoAlbum.Tests.Testing;

/// <summary>
/// In-memory test double for <see cref="BlobContainerClient"/> used by unit tests so
/// PhotoService can be exercised without a real Azure Storage account or Azurite instance.
/// Azure SDK clients expose virtual members and protected parameterless constructors
/// specifically to support this kind of test substitution.
/// </summary>
internal sealed class FakeBlobContainerClient : BlobContainerClient
{
    public ConcurrentDictionary<string, (byte[] Content, string ContentType)> Store { get; } = new();

    public override BlobClient GetBlobClient(string blobName) => new FakeBlobClient(blobName, Store);

    public bool BlobExists(string blobName) => Store.ContainsKey(blobName);
}

internal sealed class FakeBlobClient : BlobClient
{
    private readonly string _blobName;
    private readonly ConcurrentDictionary<string, (byte[] Content, string ContentType)> _store;

    public FakeBlobClient(string blobName, ConcurrentDictionary<string, (byte[] Content, string ContentType)> store)
    {
        _blobName = blobName;
        _store = store;
    }

    public override async Task<Response<BlobContentInfo>> UploadAsync(
        Stream content,
        BlobUploadOptions options,
        CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        _store[_blobName] = (buffer.ToArray(), options?.HttpHeaders?.ContentType ?? "application/octet-stream");

        var info = BlobsModelFactory.BlobContentInfo(new ETag("fake-etag"), DateTimeOffset.UtcNow, null, null, null, 0);
        return Response.FromValue(info, Mock.Of<Response>());
    }

    public override Task<Response<bool>> DeleteIfExistsAsync(
        DeleteSnapshotsOption snapshotsOption = DeleteSnapshotsOption.None,
        BlobRequestConditions? conditions = null,
        CancellationToken cancellationToken = default)
    {
        var removed = _store.TryRemove(_blobName, out _);
        return Task.FromResult(Response.FromValue(removed, Mock.Of<Response>()));
    }

    public override Task<Response<BlobDownloadResult>> DownloadContentAsync(CancellationToken cancellationToken = default)
    {
        if (!_store.TryGetValue(_blobName, out var entry))
        {
            throw new RequestFailedException(404, "The specified blob does not exist.", "BlobNotFound", null);
        }

        var result = BlobsModelFactory.BlobDownloadResult(content: BinaryData.FromBytes(entry.Content));
        return Task.FromResult(Response.FromValue(result, Mock.Of<Response>()));
    }
}
