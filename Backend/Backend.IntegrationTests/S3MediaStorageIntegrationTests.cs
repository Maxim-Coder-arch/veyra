using System.Text;
using Backend.Infrastructure.MediaStorage;
using Xunit;

namespace Backend.IntegrationTests;

/// <summary>
/// Интеграционные тесты реального S3-совместимого хранилища Timeweb Cloud.
/// Запускаются отдельно от обычного набора тестов: dotnet test Backend/Backend.IntegrationTests/Backend.IntegrationTests.csproj
/// Настройки берутся из .NET User Secrets проекта Backend (UserSecretsId "veyra-backend").
/// </summary>
[Trait("Category", "Integration")]
public sealed class S3MediaStorageIntegrationTests
{
    private const string TestPrefix = "integration-tests/";
    private const string ContentType = "text/plain";

    [Fact]
    public async Task Upload_Exists_Read_ContentType_Delete_RoundTrip()
    {
        var settings = S3IntegrationSettings.Load();
        var key = $"{TestPrefix}{Guid.NewGuid():N}/sample.txt";
        var payload = Encoding.UTF8.GetBytes($"veyra s3 integration test {DateTimeOffset.UtcNow:O}");

        using var client = S3MediaStorage.CreateClient(settings.S3);
        var storage = new S3MediaStorage(client, settings.S3);

        try
        {
            await storage.SaveAsync(key, new MemoryStream(payload), ContentType);
            Assert.True(await storage.ExistsAsync(key));

            await using (var file = await storage.OpenReadAsync(key))
            {
                Assert.NotNull(file);
                Assert.Equal(ContentType, file!.ContentType);

                using var buffer = new MemoryStream();
                await file.Content.CopyToAsync(buffer);
                Assert.Equal(payload, buffer.ToArray());
            }

            await storage.DeleteAsync(key);
            Assert.False(await storage.ExistsAsync(key));
        }
        finally
        {
            await S3IntegrationSettings.TryDeleteAsync(storage, key);
        }
    }
}
