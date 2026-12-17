using System.Text;
using Backend.Infrastructure.MediaStorage;
using Microsoft.Extensions.Configuration;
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
        var settings = LoadS3Settings();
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
            await TryDeleteAsync(storage, key);
        }
    }

    private static MediaStorageSettings LoadS3Settings()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(S3MediaStorage).Assembly, optional: true)
            .Build();

        var provider = configuration[$"{MediaStorageSettings.SectionName}:Provider"];
        if (string.IsNullOrWhiteSpace(provider))
        {
            Assert.Fail(
                "S3 integration tests require MediaStorage:Provider in .NET User Secrets " +
                "(UserSecretsId 'veyra-backend'). Configure MediaStorage:Provider=S3 and MediaStorage:S3:*.");
        }

        if (!string.Equals(provider, MediaStorageProviders.S3, StringComparison.OrdinalIgnoreCase))
        {
            Assert.Fail(
                $"S3 integration tests require MediaStorage:Provider=S3 in .NET User Secrets, but it is '{provider}'.");
        }

        var settings = configuration
            .GetSection(MediaStorageSettings.SectionName)
            .Get<MediaStorageSettings>() ?? new MediaStorageSettings();

        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(settings.S3.Endpoint)) missing.Add("MediaStorage:S3:Endpoint");
        if (string.IsNullOrWhiteSpace(settings.S3.Bucket)) missing.Add("MediaStorage:S3:Bucket");
        if (string.IsNullOrWhiteSpace(settings.S3.Region)) missing.Add("MediaStorage:S3:Region");
        if (string.IsNullOrWhiteSpace(settings.S3.AccessKey)) missing.Add("MediaStorage:S3:AccessKey");
        if (string.IsNullOrWhiteSpace(settings.S3.SecretKey)) missing.Add("MediaStorage:S3:SecretKey");

        if (missing.Count > 0)
        {
            Assert.Fail(
                "S3 integration tests require these .NET User Secrets (veyra-backend): " +
                string.Join(", ", missing));
        }

        try
        {
            settings.Validate();
        }
        catch (InvalidOperationException ex)
        {
            Assert.Fail($"S3 integration test configuration is invalid: {ex.Message}");
        }

        return settings;
    }

    private static async Task TryDeleteAsync(S3MediaStorage storage, string key)
    {
        try
        {
            await storage.DeleteAsync(key);
        }
        catch
        {
            // Очистка не должна маскировать исходную ошибку теста.
        }
    }
}
