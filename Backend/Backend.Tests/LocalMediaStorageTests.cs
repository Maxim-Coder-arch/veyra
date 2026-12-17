using System.Text;
using Backend.Infrastructure.MediaStorage;
using Xunit;

namespace Backend.Tests;

public sealed class LocalMediaStorageTests : IDisposable
{
    private readonly string _rootPath = Path.Combine(Path.GetTempPath(), $"veyra-media-tests-{Guid.NewGuid():N}");
    private readonly LocalMediaStorage _storage;

    public LocalMediaStorageTests()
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
    public async Task Save_Open_Exists_Delete_RoundTrip()
    {
        var payload = Encoding.UTF8.GetBytes("video-content");
        await _storage.SaveAsync("videos/42/original.mp4", new MemoryStream(payload), "video/mp4");

        Assert.True(await _storage.ExistsAsync("videos/42/original.mp4"));
        Assert.True(File.Exists(Path.Combine(_rootPath, "videos", "42", "original.mp4")));

        await using (var file = await _storage.OpenReadAsync("videos/42/original.mp4"))
        {
            Assert.NotNull(file);
            Assert.Equal("video/mp4", file!.ContentType);
            Assert.Equal(payload.Length, file.Length);

            using var buffer = new MemoryStream();
            await file.Content.CopyToAsync(buffer);
            Assert.Equal(payload, buffer.ToArray());
        }

        await _storage.DeleteAsync("videos/42/original.mp4");
        Assert.False(await _storage.ExistsAsync("videos/42/original.mp4"));
        await _storage.DeleteAsync("videos/42/original.mp4");
        Assert.False(await _storage.ExistsAsync("videos/42/original.mp4"));
    }

    [Fact]
    public async Task Missing_Object_Is_Reported_As_Absent()
    {
        Assert.Null(await _storage.OpenReadAsync("videos/missing.mp4"));
        Assert.False(await _storage.ExistsAsync("videos/missing.mp4"));
        await _storage.DeleteAsync("videos/missing.mp4");
        Assert.False(await _storage.ExistsAsync("videos/missing.mp4"));
    }

    [Fact]
    public async Task Save_Overwrites_Existing_Object()
    {
        await _storage.SaveAsync("videos/1/a.txt", new MemoryStream(Encoding.UTF8.GetBytes("first")));
        await _storage.SaveAsync("videos/1/a.txt", new MemoryStream(Encoding.UTF8.GetBytes("second")));

        await using var file = await _storage.OpenReadAsync("videos/1/a.txt");
        using var reader = new StreamReader(file!.Content);
        Assert.Equal("second", await reader.ReadToEndAsync());
        Assert.Empty(Directory.GetFiles(_rootPath, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Saved_ContentType_Is_Returned_On_Read()
    {
        await _storage.SaveAsync("videos/42/blob.bin", new MemoryStream(new byte[] { 1 }), "application/x-custom");

        await using var file = await _storage.OpenReadAsync("videos/42/blob.bin");
        Assert.NotNull(file);
        Assert.Equal("application/x-custom", file!.ContentType);
    }

    [Fact]
    public async Task Overwrite_Updates_ContentType()
    {
        await _storage.SaveAsync("videos/42/blob.bin", new MemoryStream(new byte[] { 1 }), "video/mp4");
        await _storage.SaveAsync("videos/42/blob.bin", new MemoryStream(new byte[] { 2 }), "application/x-new");

        await using var file = await _storage.OpenReadAsync("videos/42/blob.bin");
        Assert.Equal("application/x-new", file!.ContentType);
    }

    [Fact]
    public async Task ContentType_Is_Inferred_From_Extension_When_Not_Provided()
    {
        await _storage.SaveAsync("videos/42/poster.png", new MemoryStream(new byte[] { 1 }));

        await using var file = await _storage.OpenReadAsync("videos/42/poster.png");
        Assert.Equal("image/png", file!.ContentType);
    }

    [Fact]
    public async Task Delete_Removes_Stored_ContentType()
    {
        await _storage.SaveAsync("videos/42/blob.bin", new MemoryStream(new byte[] { 1 }), "application/x-custom");
        await _storage.DeleteAsync("videos/42/blob.bin");
        await _storage.SaveAsync("videos/42/blob.bin", new MemoryStream(new byte[] { 2 }));

        await using var file = await _storage.OpenReadAsync("videos/42/blob.bin");
        Assert.Equal("application/octet-stream", file!.ContentType);
    }

    [Fact]
    public async Task Backslash_Key_Is_Normalized_To_Nested_Path()
    {
        await _storage.SaveAsync("videos\\7\\cover.png", new MemoryStream(new byte[] { 1, 2, 3 }));

        Assert.True(await _storage.ExistsAsync("videos/7/cover.png"));
        Assert.True(File.Exists(Path.Combine(_rootPath, "videos", "7", "cover.png")));
    }

    [Fact]
    public async Task Failed_Write_DoesNot_Leave_Partial_Object()
    {
        await Assert.ThrowsAsync<IOException>(() =>
            _storage.SaveAsync("videos/fail.mp4", new FailingStream()));

        Assert.False(await _storage.ExistsAsync("videos/fail.mp4"));
        Assert.Empty(Directory.GetFiles(_rootPath, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Save_Rejects_PathTraversal_And_WritesNothingOutsideRoot()
    {
        var escapeName = $"veyra-escape-{Guid.NewGuid():N}.txt";

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _storage.SaveAsync($"../{escapeName}", new MemoryStream(new byte[] { 1 })));

        Assert.False(File.Exists(Path.Combine(_rootPath, "..", escapeName)));
        Assert.False(Directory.Exists(_rootPath));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("../outside.txt")]
    [InlineData("videos/../../outside.txt")]
    [InlineData("/etc/passwd")]
    [InlineData("C:\\Windows\\win.ini")]
    [InlineData("videos//a.mp4")]
    [InlineData("videos/./a.mp4")]
    [InlineData(".meta/videos/a.mp4.contenttype")]
    [InlineData(".META/videos/a.mp4")]
    [InlineData("videos/.\u0000a.mp4")]
    public async Task Rejects_Invalid_Keys(string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _storage.SaveAsync(key, new MemoryStream(new byte[] { 1 })));
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.OpenReadAsync(key));
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.ExistsAsync(key));
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.DeleteAsync(key));
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.GetReadUrlAsync(key, TimeSpan.FromMinutes(5)));
    }

    [Fact]
    public async Task Operations_Honor_Cancelled_Token()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _storage.SaveAsync("videos/cancelled.mp4", new MemoryStream(new byte[] { 1, 2, 3 }), cancellationToken: cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _storage.OpenReadAsync("videos/cancelled.mp4", cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _storage.ExistsAsync("videos/cancelled.mp4", cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _storage.DeleteAsync("videos/cancelled.mp4", cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _storage.GetReadUrlAsync("videos/cancelled.mp4", TimeSpan.FromMinutes(1), cts.Token));

        Assert.False(Directory.Exists(_rootPath));
    }

    [Fact]
    public async Task Cancelled_Write_Removes_Temporary_File()
    {
        using var cts = new CancellationTokenSource();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _storage.SaveAsync("videos/cancelled.mp4", new CancellingStream(cts), cancellationToken: cts.Token));

        Assert.False(await _storage.ExistsAsync("videos/cancelled.mp4"));
        Assert.Empty(Directory.GetFiles(_rootPath, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Local_Storage_DoesNot_Provide_Signed_Read_Url()
    {
        await _storage.SaveAsync("videos/42/original.mp4", new MemoryStream(new byte[] { 1 }));

        Assert.Null(await _storage.GetReadUrlAsync("videos/42/original.mp4", TimeSpan.FromMinutes(5)));
    }

    [Fact]
    public async Task Filesystem_Root_Is_Supported_As_Storage_Root()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        var storage = new LocalMediaStorage(new LocalMediaStorageSettings { RootPath = root });
        var key = $"veyra-nonexistent-{Guid.NewGuid():N}/file.mp4";

        Assert.False(await storage.ExistsAsync(key));
        Assert.Null(await storage.OpenReadAsync(key));
        Assert.Null(await storage.GetReadUrlAsync(key, TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public async Task Symlinked_Directory_Cannot_Escape_Storage_Root()
    {
        var outsidePath = Path.Combine(Path.GetTempPath(), $"veyra-outside-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outsidePath);
        try
        {
            Directory.CreateDirectory(_rootPath);
            var linkPath = Path.Combine(_rootPath, "linked");
            try
            {
                Directory.CreateSymbolicLink(linkPath, outsidePath);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
            {
                return;
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _storage.SaveAsync("linked/escape.txt", new MemoryStream(new byte[] { 1 })));
            await Assert.ThrowsAsync<InvalidOperationException>(() => _storage.ExistsAsync("linked/escape.txt"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => _storage.OpenReadAsync("linked/escape.txt"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => _storage.DeleteAsync("linked/escape.txt"));

            Assert.False(File.Exists(Path.Combine(outsidePath, "escape.txt")));
        }
        finally
        {
            Directory.Delete(outsidePath, recursive: true);
        }
    }

    [Fact]
    public async Task Symlinked_File_Cannot_Escape_Storage_Root()
    {
        var outsidePath = Path.Combine(Path.GetTempPath(), $"veyra-outside-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outsidePath);
        try
        {
            var outsideFile = Path.Combine(outsidePath, "secret.txt");
            await File.WriteAllTextAsync(outsideFile, "secret");

            Directory.CreateDirectory(_rootPath);
            var linkPath = Path.Combine(_rootPath, "escape.mp4");
            try
            {
                File.CreateSymbolicLink(linkPath, outsideFile);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
            {
                return;
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => _storage.OpenReadAsync("escape.mp4"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => _storage.ExistsAsync("escape.mp4"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => _storage.DeleteAsync("escape.mp4"));

            Assert.True(File.Exists(outsideFile));
        }
        finally
        {
            Directory.Delete(outsidePath, recursive: true);
        }
    }

    private sealed class FailingStream : Stream
    {
        private int _reads;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => ReadCore();

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(ReadCore());
        }

        private int ReadCore()
        {
            if (_reads++ > 0)
            {
                throw new IOException("Simulated read failure.");
            }

            return 1;
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class CancellingStream : Stream
    {
        private readonly CancellationTokenSource _cts;
        private int _reads;

        public CancellingStream(CancellationTokenSource cts)
        {
            _cts = cts;
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_reads++ > 0)
            {
                _cts.Cancel();
                cancellationToken.ThrowIfCancellationRequested();
            }

            return ValueTask.FromResult(1);
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
