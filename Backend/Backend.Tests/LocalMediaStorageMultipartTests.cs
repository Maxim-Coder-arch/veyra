using System.Text;
using Backend.Application.Interfaces;
using Backend.Infrastructure.MediaStorage;
using Xunit;

namespace Backend.Tests;

public sealed class LocalMediaStorageMultipartTests : IDisposable
{
    private readonly string _rootPath = Path.Combine(Path.GetTempPath(), $"veyra-media-multipart-tests-{Guid.NewGuid():N}");
    private readonly LocalMediaStorage _storage;

    public LocalMediaStorageMultipartTests()
    {
        _storage = new LocalMediaStorage(new LocalMediaStorageSettings { RootPath = _rootPath });
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }

    [Fact]
    public async Task Multipart_Upload_Assembles_Parts_Into_Object()
    {
        const string key = "videos/42/original.mp4";
        var uploadId = await _storage.InitiateMultipartUploadAsync(key, "video/mp4");

        // Локальное хранилище не отдаёт временные ссылки на загрузку частей.
        Assert.Null(await _storage.GetUploadPartUrlAsync(key, uploadId, 1, TimeSpan.FromMinutes(15)));
        Assert.Empty(await _storage.ListUploadedPartsAsync(key, uploadId));

        WritePart(uploadId, 2, Encoding.UTF8.GetBytes("world"));
        WritePart(uploadId, 1, Encoding.UTF8.GetBytes("hello-"));

        var parts = await _storage.ListUploadedPartsAsync(key, uploadId);
        Assert.Equal(new[] { 1, 2 }, parts.Select(part => part.PartNumber).ToArray());
        Assert.Equal(6, parts[0].Size);
        Assert.Equal(5, parts[1].Size);

        var completed = await _storage.CompleteMultipartUploadAsync(key, uploadId, parts);
        Assert.Equal(11, completed.Size);

        await using (var file = await _storage.OpenReadAsync(key))
        {
            Assert.NotNull(file);
            Assert.Equal("video/mp4", file!.ContentType);
            using var buffer = new MemoryStream();
            await file.Content.CopyToAsync(buffer);
            Assert.Equal("hello-world", Encoding.UTF8.GetString(buffer.ToArray()));
        }

        // После завершения загрузки частей больше нет.
        var exception = await Assert.ThrowsAsync<MediaStorageException>(() =>
            _storage.ListUploadedPartsAsync(key, uploadId));
        Assert.True(exception.IsUploadNotFound);
    }

    [Fact]
    public async Task Abort_Removes_Upload_And_Is_Idempotent()
    {
        const string key = "videos/43/original.mp4";
        var uploadId = await _storage.InitiateMultipartUploadAsync(key, "video/mp4");
        WritePart(uploadId, 1, new byte[] { 1, 2, 3 });

        await _storage.AbortMultipartUploadAsync(key, uploadId);
        await _storage.AbortMultipartUploadAsync(key, uploadId);

        var exception = await Assert.ThrowsAsync<MediaStorageException>(() =>
            _storage.ListUploadedPartsAsync(key, uploadId));
        Assert.True(exception.IsUploadNotFound);
        Assert.False(await _storage.ExistsAsync(key));
    }

    [Fact]
    public async Task Unknown_Upload_Is_Reported_As_NotFound()
    {
        var uploadId = Guid.NewGuid().ToString("N");
        var exception = await Assert.ThrowsAsync<MediaStorageException>(() =>
            _storage.ListUploadedPartsAsync("videos/44/original.mp4", uploadId));
        Assert.True(exception.IsUploadNotFound);

        var completeException = await Assert.ThrowsAsync<MediaStorageException>(() =>
            _storage.CompleteMultipartUploadAsync(
                "videos/44/original.mp4",
                uploadId,
                new[] { new MediaUploadedPart(1, "\"etag\"", 3) }));
        Assert.True(completeException.IsUploadNotFound);
    }

    [Fact]
    public async Task Multipart_Operations_Reject_Invalid_Arguments()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _storage.InitiateMultipartUploadAsync("../outside.mp4"));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _storage.AbortMultipartUploadAsync("videos/45/original.mp4", "../upload"));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _storage.ListUploadedPartsAsync("videos/45/original.mp4", "not-a-guid"));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _storage.GetUploadPartUrlAsync("videos/45/original.mp4", Guid.NewGuid().ToString("N"), 0, TimeSpan.FromMinutes(1)));
    }

    private void WritePart(string uploadId, int partNumber, byte[] content)
    {
        var directory = Path.Combine(_rootPath, ".uploads", uploadId);
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(Path.Combine(directory, $"{partNumber}.part"), content);
    }
}
