using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Amazon.Runtime;
using Amazon.S3;
using Backend.Infrastructure.MediaStorage;
using Xunit;

namespace Backend.Tests;

public sealed class S3MediaStorageTests
{
    private const string Endpoint = "https://s3.twcstorage.ru";
    private const string Bucket = "veyra-media";

    private static S3MediaStorageSettings Settings => new()
    {
        Endpoint = Endpoint,
        Bucket = Bucket,
        Region = "ru-1",
        AccessKey = "test-access-key",
        SecretKey = "test-secret-key"
    };

    [Fact]
    public async Task SaveAsync_Puts_Object_With_ContentType()
    {
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using (client)
        {
            var payload = Encoding.UTF8.GetBytes("video-content");
            await storage.SaveAsync("videos/42/original.mp4", new MemoryStream(payload), "video/mp4");

            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Put, request.Method);
            Assert.Equal("s3.twcstorage.ru", request.Uri.Host);
            Assert.Equal("/veyra-media/videos/42/original.mp4", request.Uri.AbsolutePath);
            Assert.Equal("video/mp4", request.ContentType);
            // AWS SDK передаёт потоковое тело в chunked-формате, поэтому проверяем, что данные дошли.
            Assert.Contains("video-content", Encoding.UTF8.GetString(request.Body));
        }
    }

    [Fact]
    public async Task SaveAsync_Infers_ContentType_When_Not_Provided()
    {
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using (client)
        {
            await storage.SaveAsync("videos/42/poster.png", new MemoryStream(new byte[] { 1 }));

            var request = Assert.Single(handler.Requests);
            Assert.Equal("image/png", request.ContentType);
        }
    }

    [Fact]
    public async Task SaveAsync_Streams_NonSeekable_Stream_With_Known_Length_Without_Rewind_Or_Buffering()
    {
        var events = new List<string>();
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK), events);
        using (client)
        {
            var payload = CreatePayload();
            await using var stream = new NonSeekableStream(payload, events, exposeLength: true);
            await storage.SaveAsync("videos/42/original.mp4", stream, "video/mp4");

            Assert.False(stream.SeekAttempted);
            // Поток читается уже во время отправки запроса, а не целиком до неё.
            Assert.Equal("send-start", events[0]);
            Assert.Contains("stream-read", events);
            var request = Assert.Single(handler.Requests);
            Assert.Equal("video/mp4", request.ContentType);
            Assert.True(request.Body.Length >= payload.Length);
        }
    }

    [Fact]
    public async Task SaveAsync_Spools_NonSeekable_Stream_Without_Length_And_DoesNot_Rewind()
    {
        var events = new List<string>();
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK), events);
        using (client)
        {
            var payload = CreatePayload();
            await using var stream = new NonSeekableStream(payload, events, exposeLength: false);
            await storage.SaveAsync("videos/42/original.mp4", stream, "video/mp4");

            Assert.False(stream.SeekAttempted);
            Assert.Contains("stream-read", events);
            Assert.Contains("send-start", events);
            var request = Assert.Single(handler.Requests);
            Assert.Equal("video/mp4", request.ContentType);
            Assert.True(request.Body.Length >= payload.Length);
        }
    }

    private static byte[] CreatePayload()
    {
        var payload = new byte[64 * 1024];
        for (var i = 0; i < payload.Length; i++)
        {
            payload[i] = (byte)(i % 251);
        }

        return payload;
    }

    [Fact]
    public async Task SaveAsync_Propagates_S3_Errors()
    {
        var (storage, client, _) = CreateStorage(_ => ErrorResponse(HttpStatusCode.InternalServerError, "InternalError"));
        using (client)
        {
            await Assert.ThrowsAsync<AmazonS3Exception>(() =>
                storage.SaveAsync("videos/42/original.mp4", new MemoryStream(new byte[] { 1 })));
        }
    }

    [Fact]
    public async Task OpenReadAsync_Returns_Stream_And_Metadata()
    {
        var payload = Encoding.UTF8.GetBytes("stored-bytes");
        var (storage, client, handler) = CreateStorage(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(payload)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
            return response;
        });

        using (client)
        {
            await using var file = await storage.OpenReadAsync("videos/42/original.mp4");
            Assert.NotNull(file);
            Assert.Equal("video/mp4", file!.ContentType);
            Assert.Equal(payload.Length, file.Length);

            using var buffer = new MemoryStream();
            await file.Content.CopyToAsync(buffer);
            Assert.Equal(payload, buffer.ToArray());

            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("s3.twcstorage.ru", request.Uri.Host);
            Assert.Equal("/veyra-media/videos/42/original.mp4", request.Uri.AbsolutePath);
        }
    }

    [Fact]
    public async Task OpenReadAsync_Returns_Null_When_Object_Missing()
    {
        var (storage, client, _) = CreateStorage(request => NotFoundResponse(request.Method));
        using (client)
        {
            Assert.Null(await storage.OpenReadAsync("videos/missing.mp4"));
        }
    }

    [Fact]
    public async Task OpenReadAsync_Propagates_S3_Errors()
    {
        var (storage, client, _) = CreateStorage(_ => ErrorResponse(HttpStatusCode.InternalServerError, "InternalError"));
        using (client)
        {
            await Assert.ThrowsAsync<AmazonS3Exception>(() => storage.OpenReadAsync("videos/42/original.mp4"));
        }
    }

    [Fact]
    public async Task ExistsAsync_Uses_Head_Object()
    {
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using (client)
        {
            Assert.True(await storage.ExistsAsync("videos/42/original.mp4"));

            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Head, request.Method);
            Assert.Equal("s3.twcstorage.ru", request.Uri.Host);
            Assert.Equal("/veyra-media/videos/42/original.mp4", request.Uri.AbsolutePath);
        }
    }

    [Fact]
    public async Task ExistsAsync_Returns_False_When_Object_Missing()
    {
        var (storage, client, _) = CreateStorage(request => NotFoundResponse(request.Method));
        using (client)
        {
            Assert.False(await storage.ExistsAsync("videos/missing.mp4"));
        }
    }

    [Fact]
    public async Task DeleteAsync_Deletes_Existing_Object()
    {
        var (storage, client, handler) = CreateStorage(request =>
            request.Method == HttpMethod.Delete
                ? new HttpResponseMessage(HttpStatusCode.NoContent)
                : new HttpResponseMessage(HttpStatusCode.OK));

        using (client)
        {
            Assert.True(await storage.DeleteAsync("videos/42/original.mp4"));

            Assert.Equal(2, handler.Requests.Count);
            Assert.Equal(HttpMethod.Head, handler.Requests[0].Method);
            Assert.Equal(HttpMethod.Delete, handler.Requests[1].Method);
            Assert.All(handler.Requests, request =>
            {
                Assert.Equal("s3.twcstorage.ru", request.Uri.Host);
                Assert.Equal("/veyra-media/videos/42/original.mp4", request.Uri.AbsolutePath);
            });
        }
    }

    [Fact]
    public async Task DeleteAsync_Returns_False_When_Object_Missing()
    {
        var (storage, client, handler) = CreateStorage(request => NotFoundResponse(request.Method));
        using (client)
        {
            Assert.False(await storage.DeleteAsync("videos/missing.mp4"));

            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Head, request.Method);
        }
    }

    [Fact]
    public async Task DeleteAsync_Propagates_S3_Errors()
    {
        var (storage, client, _) = CreateStorage(request =>
            request.Method == HttpMethod.Head
                ? new HttpResponseMessage(HttpStatusCode.OK)
                : ErrorResponse(HttpStatusCode.InternalServerError, "InternalError"));

        using (client)
        {
            await Assert.ThrowsAsync<AmazonS3Exception>(() => storage.DeleteAsync("videos/42/original.mp4"));
        }
    }

    [Fact]
    public async Task GetReadUrlAsync_Returns_Presigned_Get_Url()
    {
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using (client)
        {
            var before = DateTimeOffset.UtcNow;
            var result = await storage.GetReadUrlAsync("videos/42/original.mp4", TimeSpan.FromMinutes(10));
            var after = DateTimeOffset.UtcNow;

            Assert.NotNull(result);
            Assert.Empty(handler.Requests);
            Assert.Equal("https", result!.Url.Scheme);
            Assert.Equal("s3.twcstorage.ru", result.Url.Host);
            Assert.Equal("/veyra-media/videos/42/original.mp4", result.Url.AbsolutePath);
            Assert.Contains("X-Amz-Signature=", result.Url.Query);
            Assert.Contains("X-Amz-Expires=600", result.Url.Query);
            Assert.InRange(result.ExpiresAt, before.AddMinutes(10), after.AddMinutes(10));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(8 * 24 * 60)]
    public async Task GetReadUrlAsync_Rejects_Invalid_Lifetime(int minutes)
    {
        var (storage, client, _) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using (client)
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                storage.GetReadUrlAsync("videos/42/original.mp4", TimeSpan.FromMinutes(minutes)));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("../outside.mp4")]
    [InlineData("videos/../../outside.mp4")]
    [InlineData("/absolute.mp4")]
    [InlineData("videos//a.mp4")]
    public async Task Rejects_Invalid_Keys(string key)
    {
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using (client)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                storage.SaveAsync(key, new MemoryStream(new byte[] { 1 })));
            await Assert.ThrowsAsync<ArgumentException>(() => storage.OpenReadAsync(key));
            await Assert.ThrowsAsync<ArgumentException>(() => storage.ExistsAsync(key));
            await Assert.ThrowsAsync<ArgumentException>(() => storage.DeleteAsync(key));
            await Assert.ThrowsAsync<ArgumentException>(() => storage.GetReadUrlAsync(key, TimeSpan.FromMinutes(1)));
            Assert.Empty(handler.Requests);
        }
    }

    [Fact]
    public async Task Operations_Honor_Cancelled_Token()
    {
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using (client)
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                storage.SaveAsync("videos/a.mp4", new MemoryStream(new byte[] { 1 }), cancellationToken: cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => storage.OpenReadAsync("videos/a.mp4", cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => storage.ExistsAsync("videos/a.mp4", cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => storage.DeleteAsync("videos/a.mp4", cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                storage.GetReadUrlAsync("videos/a.mp4", TimeSpan.FromMinutes(1), cts.Token));

            Assert.Empty(handler.Requests);
        }
    }

    [Fact]
    public void CreateClient_Configures_S3Compatible_Endpoint()
    {
        using var client = S3MediaStorage.CreateClient(Settings);
        var config = Assert.IsType<AmazonS3Config>(client.Config);

        Assert.Equal(new Uri(Endpoint), new Uri(config.ServiceURL!));
        Assert.True(config.ForcePathStyle);
        Assert.Equal("ru-1", config.AuthenticationRegion);
    }

    private static (S3MediaStorage Storage, AmazonS3Client Client, RecordingHandler Handler) CreateStorage(
        Func<HttpRequestMessage, HttpResponseMessage> responder,
        List<string>? events = null)
    {
        var handler = new RecordingHandler(responder, events);
        var config = new AmazonS3Config
        {
            ServiceURL = Endpoint,
            AuthenticationRegion = "ru-1",
            ForcePathStyle = true,
            MaxErrorRetry = 0,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
            HttpClientFactory = new StubHttpClientFactory(handler)
        };

        var client = new AmazonS3Client(new BasicAWSCredentials("test-access-key", "test-secret-key"), config);
        return (new S3MediaStorage(client, Settings), client, handler);
    }

    private static HttpResponseMessage NotFoundResponse(HttpMethod method) =>
        new(HttpStatusCode.NotFound)
        {
            Content = method == HttpMethod.Head
                ? null
                : new StringContent(
                    "<Error><Code>NoSuchKey</Code><Message>The specified key does not exist.</Message><RequestId>req</RequestId><HostId>host</HostId></Error>",
                    Encoding.UTF8,
                    "application/xml")
        };

    private static HttpResponseMessage ErrorResponse(HttpStatusCode statusCode, string code) =>
        new(statusCode)
        {
            Content = new StringContent(
                $"<Error><Code>{code}</Code><Message>Simulated failure.</Message><RequestId>req</RequestId><HostId>host</HostId></Error>",
                Encoding.UTF8,
                "application/xml")
        };

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
        private readonly List<string>? _events;

        public RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responder, List<string>? events)
        {
            _responder = responder;
            _events = events;
        }

        public List<RecordedRequest> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            _events?.Add("send-start");

            var body = request.Content is null
                ? Array.Empty<byte>()
                : await request.Content.ReadAsByteArrayAsync(cancellationToken);

            Requests.Add(new RecordedRequest(
                request.Method,
                request.RequestUri!,
                request.Content?.Headers.ContentType?.MediaType,
                body));

            return _responder(request);
        }
    }

    private sealed record RecordedRequest(HttpMethod Method, Uri Uri, string? ContentType, byte[] Body);

    private sealed class NonSeekableStream : Stream
    {
        private readonly byte[] _data;
        private readonly List<string> _events;
        private readonly bool _exposeLength;
        private int _position;
        private bool _firstRead = true;

        public NonSeekableStream(byte[] data, List<string> events, bool exposeLength)
        {
            _data = data;
            _events = events;
            _exposeLength = exposeLength;
        }

        public bool SeekAttempted { get; private set; }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => _exposeLength ? _data.Length : throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => ReadCore(buffer.AsSpan(offset, count));

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(ReadCore(buffer.Span));
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            SeekAttempted = true;
            throw new NotSupportedException();
        }

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        private int ReadCore(Span<byte> buffer)
        {
            if (_firstRead)
            {
                _firstRead = false;
                _events.Add("stream-read");
            }

            if (_position >= _data.Length)
            {
                return 0;
            }

            var count = Math.Min(buffer.Length, _data.Length - _position);
            _data.AsSpan(_position, count).CopyTo(buffer);
            _position += count;
            return count;
        }
    }

    private sealed class StubHttpClientFactory : HttpClientFactory
    {
        private readonly HttpMessageHandler _handler;

        public StubHttpClientFactory(HttpMessageHandler handler)
        {
            _handler = handler;
        }

        public override HttpClient CreateHttpClient(IClientConfig clientConfig) =>
            new(_handler, disposeHandler: false);
    }
}
