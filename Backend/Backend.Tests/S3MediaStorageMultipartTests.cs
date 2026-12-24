using System.Net;
using System.Text;
using Amazon.Runtime;
using Amazon.S3;
using Backend.Application.Interfaces;
using Backend.Infrastructure.MediaStorage;
using Xunit;

namespace Backend.Tests;

public sealed class S3MediaStorageMultipartTests
{
    private const string Endpoint = "https://s3.twcstorage.ru";
    private const string Bucket = "veyra-media";
    private const string Key = "videos/42/original.mp4";
    private const string UploadId = "UPLOAD123";

    private static S3MediaStorageSettings Settings => new()
    {
        Endpoint = Endpoint,
        Bucket = Bucket,
        Region = "ru-1",
        AccessKey = "test-access-key",
        SecretKey = "test-secret-key"
    };

    [Fact]
    public async Task InitiateMultipartUploadAsync_Sends_Post_And_Returns_UploadId()
    {
        var (storage, client, handler) = CreateStorage(request => XmlResponse(HttpStatusCode.OK,
            "<InitiateMultipartUploadResult xmlns=\"http://s3.amazonaws.com/doc/2006-03-01/\">" +
            $"<Bucket>{Bucket}</Bucket><Key>{Key}</Key><UploadId>{UploadId}</UploadId>" +
            "</InitiateMultipartUploadResult>"));

        using (client)
        {
            var uploadId = await storage.InitiateMultipartUploadAsync(Key, "video/mp4");

            Assert.Equal(UploadId, uploadId);
            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal($"/{Bucket}/{Key}", request.Uri.AbsolutePath);
            Assert.Contains("uploads", request.Uri.Query);
            Assert.Equal("video/mp4", request.ContentType);
        }
    }

    [Fact]
    public async Task InitiateMultipartUploadAsync_Maps_S3_Errors_To_StorageException()
    {
        var (storage, client, _) = CreateStorage(_ => ErrorResponse(HttpStatusCode.InternalServerError, "InternalError"));

        using (client)
        {
            var exception = await Assert.ThrowsAsync<MediaStorageException>(() =>
                storage.InitiateMultipartUploadAsync(Key, "video/mp4"));
            Assert.False(exception.IsUploadNotFound);
            Assert.IsType<AmazonS3Exception>(exception.InnerException);
        }
    }

    [Fact]
    public async Task GetUploadPartUrlAsync_Returns_Presigned_Put_Url_Without_Http_Request()
    {
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));

        using (client)
        {
            var before = DateTimeOffset.UtcNow;
            var result = await storage.GetUploadPartUrlAsync(Key, UploadId, 3, TimeSpan.FromMinutes(15));
            var after = DateTimeOffset.UtcNow;

            Assert.NotNull(result);
            Assert.Empty(handler.Requests);
            Assert.Equal("https", result!.Url.Scheme);
            Assert.Equal("s3.twcstorage.ru", result.Url.Host);
            Assert.Equal($"/{Bucket}/{Key}", result.Url.AbsolutePath);
            Assert.Contains("partNumber=3", result.Url.Query);
            Assert.Contains($"uploadId={UploadId}", result.Url.Query);
            Assert.Contains("X-Amz-Expires=900", result.Url.Query);
            Assert.Contains("X-Amz-Signature=", result.Url.Query);
            Assert.InRange(result.ExpiresAt, before.AddMinutes(15), after.AddMinutes(15));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10001)]
    public async Task GetUploadPartUrlAsync_Rejects_Invalid_Part_Number(int partNumber)
    {
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));

        using (client)
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                storage.GetUploadPartUrlAsync(Key, UploadId, partNumber, TimeSpan.FromMinutes(15)));
            Assert.Empty(handler.Requests);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(8 * 24 * 60)]
    public async Task GetUploadPartUrlAsync_Rejects_Invalid_Lifetime(int minutes)
    {
        var (storage, client, _) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));

        using (client)
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                storage.GetUploadPartUrlAsync(Key, UploadId, 1, TimeSpan.FromMinutes(minutes)));
        }
    }

    [Fact]
    public async Task GetUploadPartUrlAsync_Rejects_Empty_UploadId()
    {
        var (storage, client, _) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));

        using (client)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                storage.GetUploadPartUrlAsync(Key, " ", 1, TimeSpan.FromMinutes(15)));
        }
    }

    [Fact]
    public async Task ListUploadedPartsAsync_Paginates_And_Sorts_Parts()
    {
        var (storage, client, handler) = CreateStorage(request =>
        {
            var query = request.RequestUri!.Query;
            if (query.Contains("part-number-marker=2"))
            {
                return XmlResponse(HttpStatusCode.OK, ListPartsXml(
                    isTruncated: false,
                    nextMarker: null,
                    PartXml(3, 1024)));
            }

            return XmlResponse(HttpStatusCode.OK, ListPartsXml(
                isTruncated: true,
                nextMarker: 2,
                PartXml(2, 33554432),
                PartXml(1, 33554432)));
        });

        using (client)
        {
            var parts = await storage.ListUploadedPartsAsync(Key, UploadId);

            Assert.Equal(3, parts.Count);
            Assert.Equal(new[] { 1, 2, 3 }, parts.Select(part => part.PartNumber).ToArray());
            Assert.Equal(33554432, parts[0].Size);
            Assert.Equal("\"etag-1\"", parts[0].ETag);
            Assert.Equal(1024, parts[2].Size);

            Assert.Equal(2, handler.Requests.Count);
            Assert.All(handler.Requests, request =>
            {
                Assert.Equal(HttpMethod.Get, request.Method);
                Assert.Equal($"/{Bucket}/{Key}", request.Uri.AbsolutePath);
                Assert.Contains($"uploadId={UploadId}", request.Uri.Query);
            });
            Assert.Contains("part-number-marker=2", handler.Requests[1].Uri.Query);
        }
    }

    [Fact]
    public async Task ListUploadedPartsAsync_Marks_Missing_Upload_As_NotFound()
    {
        var (storage, client, _) = CreateStorage(_ => ErrorResponse(HttpStatusCode.NotFound, "NoSuchUpload"));

        using (client)
        {
            var exception = await Assert.ThrowsAsync<MediaStorageException>(() =>
                storage.ListUploadedPartsAsync(Key, UploadId));
            Assert.True(exception.IsUploadNotFound);
        }
    }

    [Fact]
    public async Task CompleteMultipartUploadAsync_Sends_Parts_And_Returns_Result()
    {
        var (storage, client, handler) = CreateStorage(_ => XmlResponse(HttpStatusCode.OK,
            "<CompleteMultipartUploadResult xmlns=\"http://s3.amazonaws.com/doc/2006-03-01/\">" +
            $"<Location>https://s3.twcstorage.ru/{Bucket}/{Key}</Location><Bucket>{Bucket}</Bucket><Key>{Key}</Key>" +
            "<ETag>\"final-etag\"</ETag></CompleteMultipartUploadResult>"));

        using (client)
        {
            var parts = new[]
            {
                new MediaUploadedPart(1, "\"etag-1\"", 33554432),
                new MediaUploadedPart(2, "\"etag-2\"", 1000)
            };

            var result = await storage.CompleteMultipartUploadAsync(Key, UploadId, parts);

            Assert.Equal("\"final-etag\"", result.ETag);
            Assert.Equal(33555432, result.Size);

            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal($"/{Bucket}/{Key}", request.Uri.AbsolutePath);
            Assert.Contains($"uploadId={UploadId}", request.Uri.Query);

            var body = Encoding.UTF8.GetString(request.Body);
            Assert.Contains("<PartNumber>1</PartNumber>", body);
            Assert.Contains("<PartNumber>2</PartNumber>", body);
            Assert.Contains("etag-1", body);
            Assert.Contains("etag-2", body);
            Assert.True(body.IndexOf("etag-1", StringComparison.Ordinal) < body.IndexOf("etag-2", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task CompleteMultipartUploadAsync_Rejects_Empty_Parts()
    {
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));

        using (client)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                storage.CompleteMultipartUploadAsync(Key, UploadId, Array.Empty<MediaUploadedPart>()));
            Assert.Empty(handler.Requests);
        }
    }

    [Fact]
    public async Task CompleteMultipartUploadAsync_Maps_NoSuchUpload_To_NotFound()
    {
        var (storage, client, _) = CreateStorage(_ => ErrorResponse(HttpStatusCode.NotFound, "NoSuchUpload"));

        using (client)
        {
            var exception = await Assert.ThrowsAsync<MediaStorageException>(() =>
                storage.CompleteMultipartUploadAsync(Key, UploadId, new[] { new MediaUploadedPart(1, "\"e\"", 10) }));
            Assert.True(exception.IsUploadNotFound);
        }
    }

    [Fact]
    public async Task AbortMultipartUploadAsync_Sends_Delete()
    {
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.NoContent));

        using (client)
        {
            await storage.AbortMultipartUploadAsync(Key, UploadId);

            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Delete, request.Method);
            Assert.Equal($"/{Bucket}/{Key}", request.Uri.AbsolutePath);
            Assert.Contains($"uploadId={UploadId}", request.Uri.Query);
        }
    }

    [Fact]
    public async Task AbortMultipartUploadAsync_Is_Idempotent_When_Upload_Missing()
    {
        var (storage, client, _) = CreateStorage(_ => ErrorResponse(HttpStatusCode.NotFound, "NoSuchUpload"));

        using (client)
        {
            await storage.AbortMultipartUploadAsync(Key, UploadId);
        }
    }

    [Fact]
    public async Task AbortMultipartUploadAsync_Maps_Other_Errors()
    {
        var (storage, client, _) = CreateStorage(_ => ErrorResponse(HttpStatusCode.InternalServerError, "InternalError"));

        using (client)
        {
            var exception = await Assert.ThrowsAsync<MediaStorageException>(() =>
                storage.AbortMultipartUploadAsync(Key, UploadId));
            Assert.False(exception.IsUploadNotFound);
        }
    }

    [Fact]
    public async Task Multipart_Operations_Honor_Cancelled_Token()
    {
        var (storage, client, handler) = CreateStorage(_ => new HttpResponseMessage(HttpStatusCode.OK));

        using (client)
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                storage.InitiateMultipartUploadAsync(Key, "video/mp4", cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                storage.GetUploadPartUrlAsync(Key, UploadId, 1, TimeSpan.FromMinutes(15), cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                storage.ListUploadedPartsAsync(Key, UploadId, cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                storage.CompleteMultipartUploadAsync(Key, UploadId, new[] { new MediaUploadedPart(1, "\"e\"", 10) }, cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                storage.AbortMultipartUploadAsync(Key, UploadId, cts.Token));

            Assert.Empty(handler.Requests);
        }
    }

    private static string PartXml(int partNumber, long size) =>
        $"<Part><PartNumber>{partNumber}</PartNumber><LastModified>2026-01-01T00:00:00.000Z</LastModified>" +
        $"<ETag>\"etag-{partNumber}\"</ETag><Size>{size}</Size></Part>";

    private static string ListPartsXml(bool isTruncated, int? nextMarker, params string[] parts) =>
        "<ListPartsResult xmlns=\"http://s3.amazonaws.com/doc/2006-03-01/\">" +
        $"<Bucket>{Bucket}</Bucket><Key>{Key}</Key><UploadId>{UploadId}</UploadId>" +
        "<PartNumberMarker>0</PartNumberMarker>" +
        (nextMarker == null ? string.Empty : $"<NextPartNumberMarker>{nextMarker}</NextPartNumberMarker>") +
        $"<MaxParts>1000</MaxParts><IsTruncated>{(isTruncated ? "true" : "false")}</IsTruncated>" +
        string.Concat(parts) +
        "</ListPartsResult>";

    private static HttpResponseMessage XmlResponse(HttpStatusCode statusCode, string xml) =>
        new(statusCode)
        {
            Content = new StringContent(xml, Encoding.UTF8, "application/xml")
        };

    private static HttpResponseMessage ErrorResponse(HttpStatusCode statusCode, string code) =>
        new(statusCode)
        {
            Content = new StringContent(
                $"<Error><Code>{code}</Code><Message>Simulated failure.</Message><RequestId>req</RequestId><HostId>host</HostId></Error>",
                Encoding.UTF8,
                "application/xml")
        };

    private static (S3MediaStorage Storage, AmazonS3Client Client, RecordingHandler Handler) CreateStorage(
        Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        var handler = new RecordingHandler(responder);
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

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        public List<RecordedRequest> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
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
