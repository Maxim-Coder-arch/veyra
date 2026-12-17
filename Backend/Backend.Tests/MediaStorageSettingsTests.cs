using Amazon.S3;
using Backend.Application.Interfaces;
using Backend.Infrastructure;
using Backend.Infrastructure.MediaStorage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Tests;

public sealed class MediaStorageSettingsTests
{
    [Fact]
    public void Default_Provider_Is_Local()
    {
        Assert.Equal(MediaStorageProvider.Local, new MediaStorageSettings().ResolveProvider());
    }

    [Theory]
    [InlineData("Local", MediaStorageProvider.Local)]
    [InlineData("local", MediaStorageProvider.Local)]
    [InlineData("S3", MediaStorageProvider.S3)]
    [InlineData("s3", MediaStorageProvider.S3)]
    public void Provider_Is_Parsed_CaseInsensitive(string provider, MediaStorageProvider expected)
    {
        var settings = new MediaStorageSettings { Provider = provider };
        Assert.Equal(expected, settings.ResolveProvider());
    }

    [Fact]
    public void Unknown_Provider_Is_Rejected()
    {
        var settings = new MediaStorageSettings { Provider = "Azure" };
        var ex = Assert.Throws<InvalidOperationException>(() => settings.Validate());
        Assert.Contains("MediaStorage:Provider", ex.Message);
    }

    [Fact]
    public void Local_Provider_Requires_RootPath()
    {
        var settings = new MediaStorageSettings
        {
            Provider = MediaStorageProviders.Local,
            Local = new LocalMediaStorageSettings { RootPath = "  " }
        };
        var ex = Assert.Throws<InvalidOperationException>(() => settings.Validate());
        Assert.Contains("MediaStorage:Local:RootPath", ex.Message);
    }

    [Fact]
    public void Local_Provider_Accepts_Relative_RootPath()
    {
        var settings = new MediaStorageSettings
        {
            Provider = MediaStorageProviders.Local,
            Local = new LocalMediaStorageSettings { RootPath = "media" }
        };
        settings.Validate();
    }

    [Fact]
    public void Local_Provider_Rejects_Existing_File_As_RootPath()
    {
        var file = Path.GetTempFileName();
        try
        {
            var settings = new MediaStorageSettings
            {
                Provider = MediaStorageProviders.Local,
                Local = new LocalMediaStorageSettings { RootPath = file }
            };
            Assert.Throws<InvalidOperationException>(() => settings.Validate());
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void Local_Provider_Rejects_Invalid_Path()
    {
        var settings = new MediaStorageSettings
        {
            Provider = MediaStorageProviders.Local,
            Local = new LocalMediaStorageSettings { RootPath = "media\0dir" }
        };
        Assert.Throws<InvalidOperationException>(() => settings.Validate());
    }

    [Fact]
    public void S3_Provider_Requires_All_Connection_Settings()
    {
        var settings = new MediaStorageSettings
        {
            Provider = MediaStorageProviders.S3,
            S3 = new S3MediaStorageSettings()
        };
        var ex = Assert.Throws<InvalidOperationException>(() => settings.Validate());
        Assert.Contains("MediaStorage:S3:Endpoint", ex.Message);
        Assert.Contains("MediaStorage:S3:Bucket", ex.Message);
        Assert.Contains("MediaStorage:S3:Region", ex.Message);
        Assert.Contains("MediaStorage:S3:AccessKey", ex.Message);
        Assert.Contains("MediaStorage:S3:SecretKey", ex.Message);
    }

    [Fact]
    public void S3_Missing_Settings_Error_Does_Not_Leak_Secrets()
    {
        var settings = new MediaStorageSettings
        {
            Provider = MediaStorageProviders.S3,
            S3 = new S3MediaStorageSettings
            {
                Endpoint = "https://s3.twcstorage.ru",
                Bucket = "veyra-media",
                Region = "ru-1",
                AccessKey = "test-access-key-value",
                SecretKey = ""
            }
        };
        var ex = Assert.Throws<InvalidOperationException>(() => settings.Validate());
        Assert.Contains("MediaStorage:S3:SecretKey", ex.Message);
        Assert.DoesNotContain("test-access-key-value", ex.Message);
    }

    [Theory]
    [InlineData("s3.twcstorage.ru")]
    [InlineData("ftp://s3.twcstorage.ru")]
    public void S3_Provider_Requires_Absolute_Http_Endpoint(string endpoint)
    {
        var settings = new MediaStorageSettings
        {
            Provider = MediaStorageProviders.S3,
            S3 = new S3MediaStorageSettings
            {
                Endpoint = endpoint,
                Bucket = "veyra-media",
                Region = "ru-1",
                AccessKey = "access",
                SecretKey = "secret"
            }
        };
        var ex = Assert.Throws<InvalidOperationException>(() => settings.Validate());
        Assert.Contains("MediaStorage:S3:Endpoint", ex.Message);
    }

    [Fact]
    public void S3_Valid_Settings_Pass_Validation()
    {
        var settings = new MediaStorageSettings
        {
            Provider = MediaStorageProviders.S3,
            S3 = new S3MediaStorageSettings
            {
                Endpoint = "https://s3.twcstorage.ru",
                Bucket = "veyra-media",
                Region = "ru-1",
                AccessKey = "access",
                SecretKey = "secret"
            }
        };
        settings.Validate();
    }

    [Fact]
    public void Infrastructure_Registers_Local_Storage_By_Provider()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), $"veyra-media-di-{Guid.NewGuid():N}");
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["MediaStorage:Provider"] = "Local",
            ["MediaStorage:Local:RootPath"] = rootPath
        });

        var storage = provider.GetRequiredService<IMediaStorage>();
        Assert.IsType<LocalMediaStorage>(storage);
        Assert.Same(storage, provider.GetRequiredService<IMediaStorage>());
    }

    [Fact]
    public void Infrastructure_Registers_S3_Storage_With_Singleton_Client()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["MediaStorage:Provider"] = "S3",
            ["MediaStorage:S3:Endpoint"] = "https://s3.twcstorage.ru",
            ["MediaStorage:S3:Bucket"] = "veyra-media",
            ["MediaStorage:S3:Region"] = "ru-1",
            ["MediaStorage:S3:AccessKey"] = "access",
            ["MediaStorage:S3:SecretKey"] = "secret"
        });

        var storage = provider.GetRequiredService<IMediaStorage>();
        Assert.IsType<S3MediaStorage>(storage);

        var client = provider.GetRequiredService<IAmazonS3>();
        Assert.Same(client, provider.GetRequiredService<IAmazonS3>());
    }

    [Fact]
    public void Infrastructure_Validates_MediaStorage_Settings_On_Startup()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => BuildProvider(new Dictionary<string, string?>
        {
            ["MediaStorage:Provider"] = "S3"
        }));
        Assert.Contains("MediaStorage:S3:Endpoint", exception.Message);
    }

    private static ServiceProvider BuildProvider(Dictionary<string, string?> mediaStorageValues)
    {
        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=unused;Username=unused;Password=unused",
            ["Jwt:Key"] = "test-only-signing-key-0123456789abcdef0123456789",
            ["Jwt:Issuer"] = "veyra_api",
            ["Jwt:Audience"] = "veyra_clients"
        };

        foreach (var pair in mediaStorageValues)
        {
            values[pair.Key] = pair.Value;
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider();
    }
}
