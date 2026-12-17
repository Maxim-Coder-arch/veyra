using Backend.Application.Interfaces;
using Backend.Infrastructure.MediaStorage;
using Xunit;

namespace Backend.IntegrationTests;

/// <summary>
/// Интеграционные тесты прямой Multipart-загрузки в реальное S3-совместимое хранилище Timeweb Cloud.
/// Запускаются отдельно от обычного набора тестов:
/// dotnet test Backend/Backend.IntegrationTests/Backend.IntegrationTests.csproj --filter "Category=Integration"
/// </summary>
[Trait("Category", "Integration")]
public sealed class S3MultipartUploadIntegrationTests
{
    private const string TestPrefix = "integration-tests/";
    private const string ContentType = "video/mp4";

    // S3 требует не менее 5 MiB для каждой части, кроме последней.
    private const int MinPartSize = 5 * 1024 * 1024;

    [Fact]
    public async Task Multipart_Presigned_Put_List_Complete_And_Read_RoundTrip()
    {
        var settings = S3IntegrationSettings.Load();
        var key = $"{TestPrefix}{Guid.NewGuid():N}/original.mp4";
        var firstPart = CreatePayload(MinPartSize, seed: 1);
        var secondPart = CreatePayload(1024, seed: 2);

        using var client = S3MediaStorage.CreateClient(settings.S3);
        var storage = new S3MediaStorage(client, settings.S3);
        string? uploadId = null;

        try
        {
            uploadId = await storage.InitiateMultipartUploadAsync(key, ContentType);

            var firstUrl = await storage.GetUploadPartUrlAsync(key, uploadId, 1, TimeSpan.FromMinutes(15));
            var secondUrl = await storage.GetUploadPartUrlAsync(key, uploadId, 2, TimeSpan.FromMinutes(15));
            Assert.NotNull(firstUrl);
            Assert.NotNull(secondUrl);

            using (var httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(2) })
            {
                await PutPartAsync(httpClient, firstUrl!.Url, firstPart);
                await PutPartAsync(httpClient, secondUrl!.Url, secondPart);
            }

            var uploadedParts = await storage.ListUploadedPartsAsync(key, uploadId);
            Assert.Equal(new[] { 1, 2 }, uploadedParts.Select(part => part.PartNumber).ToArray());
            Assert.Equal(firstPart.Length, uploadedParts[0].Size);
            Assert.Equal(secondPart.Length, uploadedParts[1].Size);
            Assert.All(uploadedParts, part => Assert.False(string.IsNullOrEmpty(part.ETag)));

            var completed = await storage.CompleteMultipartUploadAsync(key, uploadId, uploadedParts);
            Assert.Equal(firstPart.Length + secondPart.Length, completed.Size);

            Assert.True(await storage.ExistsAsync(key));
            await using (var file = await storage.OpenReadAsync(key))
            {
                Assert.NotNull(file);
                Assert.Equal(ContentType, file!.ContentType);
                Assert.Equal(firstPart.Length + secondPart.Length, file.Length);

                using var buffer = new MemoryStream();
                await file.Content.CopyToAsync(buffer);
                var content = buffer.ToArray();
                Assert.Equal(firstPart.Length + secondPart.Length, content.Length);
                Assert.True(content.AsSpan(0, firstPart.Length).SequenceEqual(firstPart));
                Assert.True(content.AsSpan(firstPart.Length).SequenceEqual(secondPart));
            }

            // После завершения загрузки частей в хранилище больше нет.
            var listAfterComplete = await Assert.ThrowsAsync<MediaStorageException>(() =>
                storage.ListUploadedPartsAsync(key, uploadId));
            Assert.True(listAfterComplete.IsUploadNotFound);

            // Прерывание уже завершённой загрузки идемпотентно.
            await storage.AbortMultipartUploadAsync(key, uploadId);
        }
        finally
        {
            if (uploadId != null)
            {
                await S3IntegrationSettings.TryAbortAsync(storage, key, uploadId);
            }

            await S3IntegrationSettings.TryDeleteAsync(storage, key);
        }

        Assert.False(await storage.ExistsAsync(key));
    }

    [Fact]
    public async Task Abort_Discards_Multipart_Upload_And_Is_Idempotent()
    {
        var settings = S3IntegrationSettings.Load();
        var key = $"{TestPrefix}{Guid.NewGuid():N}/aborted.mp4";

        using var client = S3MediaStorage.CreateClient(settings.S3);
        var storage = new S3MediaStorage(client, settings.S3);
        string? uploadId = null;

        try
        {
            uploadId = await storage.InitiateMultipartUploadAsync(key, ContentType);
            var partUrl = await storage.GetUploadPartUrlAsync(key, uploadId, 1, TimeSpan.FromMinutes(15));
            Assert.NotNull(partUrl);

            using (var httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(2) })
            {
                await PutPartAsync(httpClient, partUrl!.Url, CreatePayload(MinPartSize, seed: 3));
            }

            var uploadedParts = await storage.ListUploadedPartsAsync(key, uploadId);
            Assert.Single(uploadedParts);

            await storage.AbortMultipartUploadAsync(key, uploadId);
            await storage.AbortMultipartUploadAsync(key, uploadId);

            var listAfterAbort = await Assert.ThrowsAsync<MediaStorageException>(() =>
                storage.ListUploadedPartsAsync(key, uploadId));
            Assert.True(listAfterAbort.IsUploadNotFound);
            Assert.False(await storage.ExistsAsync(key));
        }
        finally
        {
            if (uploadId != null)
            {
                await S3IntegrationSettings.TryAbortAsync(storage, key, uploadId);
            }

            await S3IntegrationSettings.TryDeleteAsync(storage, key);
        }
    }

    private static async Task PutPartAsync(HttpClient httpClient, Uri url, byte[] payload)
    {
        using var content = new ByteArrayContent(payload);
        using var response = await httpClient.PutAsync(url, content);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.Fail(
                $"Presigned PUT failed with {(int)response.StatusCode} {response.StatusCode}: {body}");
        }
    }

    private static byte[] CreatePayload(int size, int seed)
    {
        var payload = new byte[size];
        var random = new Random(seed);
        random.NextBytes(payload);
        return payload;
    }
}
