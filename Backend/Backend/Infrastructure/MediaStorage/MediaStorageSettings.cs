namespace Backend.Infrastructure.MediaStorage;

public static class MediaStorageProviders
{
    public const string Local = "Local";
    public const string S3 = "S3";
}

public enum MediaStorageProvider
{
    Local,
    S3
}

public class MediaStorageSettings
{
    public const string SectionName = "MediaStorage";

    public string Provider { get; set; } = MediaStorageProviders.Local;
    public LocalMediaStorageSettings Local { get; set; } = new();
    public S3MediaStorageSettings S3 { get; set; } = new();

    public MediaStorageProvider ResolveProvider()
    {
        if (string.Equals(Provider, MediaStorageProviders.Local, StringComparison.OrdinalIgnoreCase))
        {
            return MediaStorageProvider.Local;
        }

        if (string.Equals(Provider, MediaStorageProviders.S3, StringComparison.OrdinalIgnoreCase))
        {
            return MediaStorageProvider.S3;
        }

        throw new InvalidOperationException(
            $"MediaStorage:Provider has an unsupported value. Supported values are '{MediaStorageProviders.Local}' and '{MediaStorageProviders.S3}'.");
    }

    public void Validate()
    {
        if (ResolveProvider() == MediaStorageProvider.Local)
        {
            MediaStoragePath.ResolveRoot(Local.RootPath);
            return;
        }

        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(S3.Endpoint)) missing.Add("MediaStorage:S3:Endpoint");
        if (string.IsNullOrWhiteSpace(S3.Bucket)) missing.Add("MediaStorage:S3:Bucket");
        if (string.IsNullOrWhiteSpace(S3.Region)) missing.Add("MediaStorage:S3:Region");
        if (string.IsNullOrWhiteSpace(S3.AccessKey)) missing.Add("MediaStorage:S3:AccessKey");
        if (string.IsNullOrWhiteSpace(S3.SecretKey)) missing.Add("MediaStorage:S3:SecretKey");

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"S3 media storage is selected but required settings are missing: {string.Join(", ", missing)}. " +
                "Set them via environment variables (for example MediaStorage__S3__Endpoint) or user secrets.");
        }

        if (!Uri.TryCreate(S3.Endpoint, UriKind.Absolute, out var endpoint) ||
            (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException("MediaStorage:S3:Endpoint must be an absolute http or https URL.");
        }
    }
}

public class LocalMediaStorageSettings
{
    public string RootPath { get; set; } = string.Empty;
}

public class S3MediaStorageSettings
{
    public string Endpoint { get; set; } = string.Empty;
    public string Bucket { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
}
