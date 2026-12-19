using System.Text.Json;
using Backend.Application;
using Backend.Application.Interfaces;
using Backend.Infrastructure;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BackendSeeder.Tests;

/// <summary>Создаёт временную структуру MediaSeeder с манифестами и файлами-заглушками.</summary>
public sealed class TempMediaSeeder : IDisposable
{
    public string Root { get; }
    public string BatchId { get; set; } = "test-batch";
    public List<CreatorEntry> Creators { get; } = new();
    public List<VideoEntry> Videos { get; } = new();

    public TempMediaSeeder()
    {
        Root = Path.Combine(Path.GetTempPath(), "veyra-seeder-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(Root, "data", "manifests"));
        Directory.CreateDirectory(Path.Combine(Root, "data", "media", "videos"));
        Directory.CreateDirectory(Path.Combine(Root, "data", "media", "shorts"));
    }

    public static TempMediaSeeder WithDefaultContent(int creators = 2, int regular = 1, int shorts = 1)
    {
        var seeder = new TempMediaSeeder();
        for (var index = 1; index <= creators; index++)
        {
            seeder.Creators.Add(new CreatorEntry
            {
                Id = $"creator-{index:00}",
                Username = $"seed_creator_{index:00}",
                DisplayName = $"Автор {index}",
                Slug = $"seed-creator-{index:00}",
                Description = $"Описание автора {index}",
                Email = $"seed_creator_{index:00}@seed.veyra.local"
            });
        }

        var counter = 0;
        for (var index = 0; index < regular; index++)
        {
            counter++;
            seeder.AddVideo($"wm-regular{counter:0000}", "Video", "Путешествия", seeder.Creators[counter % seeder.Creators.Count].Id);
        }

        for (var index = 0; index < shorts; index++)
        {
            counter++;
            seeder.AddVideo($"wm-short{counter:0000}", "Short", "Животные", seeder.Creators[counter % seeder.Creators.Count].Id);
        }

        seeder.WriteManifests();
        return seeder;
    }

    public VideoEntry AddVideo(string id, string contentType, string category, string authorId, int size = 128)
    {
        var folder = contentType == "Short" ? "shorts" : "videos";
        var relative = $"data/media/{folder}/{id}.webm";
        var fullPath = Path.Combine(Root, relative);
        File.WriteAllBytes(fullPath, Enumerable.Range(0, size).Select(i => (byte)(i % 251)).ToArray());

        var entry = new VideoEntry
        {
            Id = id,
            ContentType = contentType,
            Title = $"Видео {id}",
            Description = $"Описание {id}\n\nАтрибуция источника.",
            Category = category,
            AuthorId = authorId,
            File = relative,
            FileSizeBytes = size,
            Metadata = new VideoMetadata
            {
                DurationSeconds = contentType == "Short" ? 45 : 120,
                Width = contentType == "Short" ? 1080 : 1920,
                Height = contentType == "Short" ? 1920 : 1080,
                Orientation = contentType == "Short" ? "portrait" : "landscape",
                Format = "webm",
                VideoCodec = "vp9",
                AudioCodec = "opus",
                HasAudio = true,
                Fps = 30,
                SizeBytes = size
            },
            Source = new VideoSource
            {
                Name = "Wikimedia Commons",
                PageUrl = $"https://commons.wikimedia.org/wiki/File:{id}.webm",
                DownloadUrl = $"https://upload.wikimedia.org/{id}.webm",
                Author = "Test Author",
                License = "CC BY 4.0",
                LicenseUrl = "https://creativecommons.org/licenses/by/4.0",
                Attribution = $"«Видео {id}» — Test Author, CC BY 4.0."
            }
        };
        Videos.Add(entry);
        return entry;
    }

    public void WriteManifests()
    {
        var manifests = Path.Combine(Root, "data", "manifests");
        var generatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var options = new JsonSerializerOptions { WriteIndented = true };

        File.WriteAllText(Path.Combine(manifests, "creators.json"), JsonSerializer.Serialize(new
        {
            manifestVersion = 1,
            batchId = BatchId,
            generatedAt,
            creators = Creators
        }, options));

        File.WriteAllText(Path.Combine(manifests, "videos.json"), JsonSerializer.Serialize(new
        {
            manifestVersion = 1,
            batchId = BatchId,
            generatedAt,
            videos = Videos.Select(video => new
            {
                id = video.Id,
                contentType = video.ContentType,
                title = video.Title,
                description = video.Description,
                category = video.Category,
                authorId = video.AuthorId,
                file = video.File,
                fileSizeBytes = video.FileSizeBytes,
                metadata = video.Metadata,
                source = new
                {
                    name = video.Source.Name,
                    page_url = video.Source.PageUrl,
                    download_url = video.Source.DownloadUrl,
                    author = video.Source.Author,
                    license = video.Source.License,
                    license_url = video.Source.LicenseUrl,
                    attribution = video.Source.Attribution
                }
            })
        }, options));

        var categories = Videos
            .GroupBy(v => v.Category)
            .ToDictionary(group => group.Key, group => group.Count());

        File.WriteAllText(Path.Combine(manifests, "seed-batch.json"), JsonSerializer.Serialize(new
        {
            manifestVersion = 1,
            batchId = BatchId,
            generatedAt,
            counts = new
            {
                creators = Creators.Count,
                regularVideos = Videos.Count(v => v.ContentType == "Video"),
                shorts = Videos.Count(v => v.ContentType == "Short"),
                totalVideos = Videos.Count
            },
            totalSizeBytes = Videos.Sum(v => v.FileSizeBytes),
            categories,
            files = new
            {
                creators = "data/manifests/creators.json",
                videos = "data/manifests/videos.json"
            }
        }, options));
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
        catch (IOException)
        {
            // Временная папка не должна ронять тесты.
        }
    }
}

/// <summary>Хранилище в памяти, поддерживающее presigned URL для частей multipart-загрузки.</summary>
public sealed class TestMediaStorage : IMediaStorage
{
    private readonly Dictionary<string, UploadState> _uploads = new();
    private readonly Dictionary<string, long> _objects = new();
    private int _counter;

    public string? LastCompletedKey { get; private set; }

    public void AddPart(string uploadId, int partNumber, long size)
    {
        if (!_uploads.TryGetValue(uploadId, out var upload))
        {
            throw new InvalidOperationException($"Unknown upload {uploadId}");
        }

        upload.Parts[partNumber] = size;
    }

    public Task<string> InitiateMultipartUploadAsync(string key, string? contentType = null, CancellationToken cancellationToken = default)
    {
        var uploadId = $"upload-{++_counter}";
        _uploads[uploadId] = new UploadState { Key = key };
        return Task.FromResult(uploadId);
    }

    public Task<MediaUploadPartUrl?> GetUploadPartUrlAsync(string key, string uploadId, int partNumber, TimeSpan expiresIn, CancellationToken cancellationToken = default)
    {
        if (!_uploads.ContainsKey(uploadId))
        {
            throw new MediaStorageException("Multipart upload was not found.", isUploadNotFound: true);
        }

        var url = new Uri($"https://storage.test/upload/{uploadId}/part/{partNumber}");
        return Task.FromResult<MediaUploadPartUrl?>(new MediaUploadPartUrl(url, DateTimeOffset.UtcNow.Add(expiresIn)));
    }

    public Task<IReadOnlyList<MediaUploadedPart>> ListUploadedPartsAsync(string key, string uploadId, CancellationToken cancellationToken = default)
    {
        if (!_uploads.TryGetValue(uploadId, out var upload))
        {
            throw new MediaStorageException("Multipart upload was not found.", isUploadNotFound: true);
        }

        IReadOnlyList<MediaUploadedPart> parts = upload.Parts
            .OrderBy(pair => pair.Key)
            .Select(pair => new MediaUploadedPart(pair.Key, $"\"etag-{pair.Key}\"", pair.Value))
            .ToList();
        return Task.FromResult(parts);
    }

    public Task<MediaCompletedUpload> CompleteMultipartUploadAsync(string key, string uploadId, IReadOnlyList<MediaUploadedPart> parts, CancellationToken cancellationToken = default)
    {
        if (!_uploads.TryGetValue(uploadId, out var upload))
        {
            throw new MediaStorageException("Multipart upload was not found.", isUploadNotFound: true);
        }

        var total = parts.Sum(part => part.Size);
        _objects[key] = total;
        upload.Completed = true;
        LastCompletedKey = key;
        return Task.FromResult(new MediaCompletedUpload("\"final-etag\"", total));
    }

    public Task AbortMultipartUploadAsync(string key, string uploadId, CancellationToken cancellationToken = default)
    {
        _uploads.Remove(uploadId);
        return Task.CompletedTask;
    }

    public Task SaveAsync(string key, Stream content, string? contentType = null, CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        content.CopyTo(buffer);
        _objects[key] = buffer.Length;
        return Task.CompletedTask;
    }

    public Task<MediaFile?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        if (_objects.TryGetValue(key, out var size))
        {
            return Task.FromResult<MediaFile?>(new MediaFile(new MemoryStream(new byte[size]), "video/webm", size));
        }

        return Task.FromResult<MediaFile?>(null);
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(_objects.ContainsKey(key));

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        _objects.Remove(key);
        return Task.CompletedTask;
    }

    public Task<MediaReadUrl?> GetReadUrlAsync(string key, TimeSpan expiresIn, CancellationToken cancellationToken = default) =>
        Task.FromResult<MediaReadUrl?>(new MediaReadUrl(new Uri($"https://storage.test/read/{key}"), DateTimeOffset.UtcNow.Add(expiresIn)));

    private sealed class UploadState
    {
        public string Key { get; init; } = string.Empty;
        public Dictionary<int, long> Parts { get; } = new();
        public bool Completed { get; set; }
    }
}

/// <summary>Имитирует PUT частей по presigned URL: записывает размер части в TestMediaStorage.</summary>
public sealed class TestPartUploader : IPartUploader
{
    private readonly TestMediaStorage _storage;
    public List<(string UploadId, int PartNumber, int Length)> Uploads { get; } = new();

    public TestPartUploader(TestMediaStorage storage)
    {
        _storage = storage;
    }

    public Task UploadPartAsync(Uri url, byte[] buffer, int length, CancellationToken cancellationToken = default)
    {
        var segments = url.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var uploadId = segments[1];
        var partNumber = int.Parse(segments[3]);
        _storage.AddPart(uploadId, partNumber, length);
        Uploads.Add((uploadId, partNumber, length));
        return Task.CompletedTask;
    }
}

/// <summary>Собранный DI-контейнер для тестов импорта на InMemory-БД.</summary>
public sealed class TestHost : IDisposable
{
    public ServiceProvider Provider { get; }
    public IConfiguration Configuration { get; }
    public TestMediaStorage Storage { get; } = new();
    public TestPartUploader Uploader { get; }
    public string DatabaseName { get; } = "seeder-tests-" + Guid.NewGuid().ToString("N");

    public TestHost()
    {
        Configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=seeder-tests;Username=test;Password=test",
                ["Jwt:Key"] = "test-only-signing-key-0123456789abcdef0123456789",
                ["Jwt:Issuer"] = "veyra_api",
                ["Jwt:Audience"] = "veyra_clients",
                ["VideoProcessing:Enabled"] = "false",
                ["VideoStats:Enabled"] = "false",
                ["MediaStorage:Provider"] = "Local",
                ["MediaStorage:Local:RootPath"] = Path.Combine(Path.GetTempPath(), "veyra-seeder-tests-media")
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(Configuration);

        services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
        services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
        services.RemoveAll<ApplicationDbContext>();
        services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(DatabaseName));

        services.RemoveAll<IMediaStorage>();
        services.AddSingleton<IMediaStorage>(Storage);

        Provider = services.BuildServiceProvider();
        Uploader = new TestPartUploader(Storage);
    }

    public async Task SeedCategoriesAsync(params string[] names)
    {
        using var scope = Provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        foreach (var name in names)
        {
            db.Categories.Add(new Backend.Domain.Entities.Category { Id = Guid.NewGuid(), Name = name });
        }

        await db.SaveChangesAsync();
    }

    public SeedRunner CreateRunner(TempMediaSeeder seeder, SeederOptions? options = null)
    {
        options ??= new SeederOptions
        {
            Command = "run",
            MediaSeederRoot = seeder.Root,
            StatePath = Path.Combine(seeder.Root, "state", "seeder-state.json"),
            ReportPath = Path.Combine(seeder.Root, "state", "report.json"),
            AllowRemoteWrite = true
        };
        options.MediaSeederRoot = seeder.Root;
        var store = new StateStore(options.StatePath);
        return new SeedRunner(Provider.GetRequiredService<IServiceScopeFactory>(), Configuration, options, store, Uploader);
    }

    public void Dispose()
    {
        Provider.Dispose();
    }
}
