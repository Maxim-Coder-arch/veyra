using Backend.Infrastructure.MediaStorage;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Backend.IntegrationTests;

/// <summary>
/// Загрузка настроек реального S3-совместимого хранилища Timeweb Cloud
/// из .NET User Secrets проекта Backend (UserSecretsId "veyra-backend").
/// </summary>
internal static class S3IntegrationSettings
{
    public static MediaStorageSettings Load()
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

    public static async Task TryDeleteAsync(S3MediaStorage storage, string key)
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

    public static async Task TryAbortAsync(S3MediaStorage storage, string key, string uploadId)
    {
        try
        {
            await storage.AbortMultipartUploadAsync(key, uploadId);
        }
        catch
        {
            // Очистка не должна маскировать исходную ошибку теста.
        }
    }
}
