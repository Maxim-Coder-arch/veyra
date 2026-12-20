using System.Text.RegularExpressions;

namespace BackendSeeder;

public sealed class ValidationResult
{
    public List<string> Errors { get; } = new();
    public List<string> Warnings { get; } = new();
    public bool IsValid => Errors.Count == 0;

    public void AddError(string message) => Errors.Add(message);
    public void AddWarning(string message) => Warnings.Add(message);
}

public static class ManifestValidator
{
    public const int SupportedManifestVersion = 1;
    public const int MinCreators = 20;
    public const int ExpectedVideos = 65;
    public const int ExpectedRegular = 45;
    public const int ExpectedShorts = 20;

    private static readonly Regex CreatorIdPattern = new("^creator-[0-9]{2,}$", RegexOptions.Compiled);
    private static readonly Regex UsernamePattern = new("^[A-Za-z0-9_.-]{3,30}$", RegexOptions.Compiled);
    private static readonly Regex SlugPattern = new("^[a-z0-9-]{3,60}$", RegexOptions.Compiled);
    private static readonly Regex VideoIdPattern = new("^[a-z0-9]+-[a-z0-9-]{4,64}$", RegexOptions.Compiled);
    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly Regex MediaFilePattern = new(
        @"^data/media/(videos|shorts)/[A-Za-z0-9._-]+\.(webm|mp4|mov|mkv)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Читает манифесты из &lt;mediaSeederRoot&gt;/data/manifests и проверяет структуру.</summary>
    public static async Task<(LoadedManifests? Manifests, ValidationResult Result)> LoadAsync(
        string mediaSeederRoot,
        CancellationToken cancellationToken = default)
    {
        var result = new ValidationResult();
        var manifestsRoot = Path.Combine(mediaSeederRoot, "data", "manifests");
        var creatorsPath = Path.Combine(manifestsRoot, "creators.json");
        var videosPath = Path.Combine(manifestsRoot, "videos.json");
        var batchPath = Path.Combine(manifestsRoot, "seed-batch.json");

        foreach (var path in new[] { creatorsPath, videosPath, batchPath })
        {
            if (!File.Exists(path))
            {
                result.AddError($"Манифест не найден: {path}");
            }
        }

        if (!result.IsValid)
        {
            return (null, result);
        }

        CreatorsManifest creators;
        VideosManifest videos;
        SeedBatchManifest batch;
        try
        {
            creators = await ManifestJson.ReadAsync<CreatorsManifest>(creatorsPath, cancellationToken);
            videos = await ManifestJson.ReadAsync<VideosManifest>(videosPath, cancellationToken);
            batch = await ManifestJson.ReadAsync<SeedBatchManifest>(batchPath, cancellationToken);
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidDataException or IOException)
        {
            result.AddError($"Не удалось прочитать манифесты: {ex.Message}");
            return (null, result);
        }

        var manifests = new LoadedManifests { Creators = creators, Videos = videos, Batch = batch };
        ValidateStructure(manifests, mediaSeederRoot, result);
        return (manifests, result);
    }

    public static void ValidateStructure(LoadedManifests manifests, string mediaSeederRoot, ValidationResult result)
    {
        var creators = manifests.Creators;
        var videos = manifests.Videos;
        var batch = manifests.Batch;

        if (creators.ManifestVersion != SupportedManifestVersion)
            result.AddError($"creators.json: неподдерживаемая версия формата {creators.ManifestVersion}");
        if (videos.ManifestVersion != SupportedManifestVersion)
            result.AddError($"videos.json: неподдерживаемая версия формата {videos.ManifestVersion}");
        if (batch.ManifestVersion != SupportedManifestVersion)
            result.AddError($"seed-batch.json: неподдерживаемая версия формата {batch.ManifestVersion}");

        if (string.IsNullOrWhiteSpace(batch.BatchId))
            result.AddError("seed-batch.json: не указан batchId");
        if (creators.BatchId != batch.BatchId || videos.BatchId != batch.BatchId)
            result.AddError("batchId в creators.json, videos.json и seed-batch.json должен совпадать");
        if (batch.GeneratedAt == default)
            result.AddError("seed-batch.json: не указан generatedAt");

        if (creators.Creators.Count == 0)
            result.AddError("creators.json: список авторов пуст");
        if (creators.Creators.Count < MinCreators)
            result.AddWarning($"creators.json: авторов {creators.Creators.Count}, ожидалось не меньше {MinCreators}");

        var creatorIds = new HashSet<string>(StringComparer.Ordinal);
        var usernames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var slugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var emails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var creator in creators.Creators)
        {
            var prefix = $"creators.json [{creator.Id}]";
            if (!CreatorIdPattern.IsMatch(creator.Id))
                result.AddError($"{prefix}: некорректный id");
            if (!creatorIds.Add(creator.Id))
                result.AddError($"{prefix}: дублирующийся id");
            if (!UsernamePattern.IsMatch(creator.Username))
                result.AddError($"{prefix}: некорректный username '{creator.Username}'");
            if (!usernames.Add(creator.Username))
                result.AddError($"{prefix}: дублирующийся username '{creator.Username}'");
            if (string.IsNullOrWhiteSpace(creator.DisplayName) || creator.DisplayName.Length > 50)
                result.AddError($"{prefix}: некорректный displayName");
            if (!SlugPattern.IsMatch(creator.Slug))
                result.AddError($"{prefix}: некорректный slug '{creator.Slug}'");
            if (!slugs.Add(creator.Slug))
                result.AddError($"{prefix}: дублирующийся slug '{creator.Slug}'");
            if (!EmailPattern.IsMatch(creator.Email))
                result.AddError($"{prefix}: некорректный email '{creator.Email}'");
            if (!emails.Add(creator.Email))
                result.AddError($"{prefix}: дублирующийся email '{creator.Email}'");
            if (creator.Description.Length > 500)
                result.AddError($"{prefix}: описание длиннее 500 символов");
            if (creator.AvatarUrl != null || creator.BannerUrl != null)
                result.AddError($"{prefix}: аватары и обложки должны быть null");
        }

        if (videos.Videos.Count == 0)
            result.AddError("videos.json: список видео пуст");
        if (videos.Videos.Count != ExpectedVideos)
            result.AddWarning($"videos.json: видео {videos.Videos.Count}, ожидалось {ExpectedVideos}");

        var rootFull = Path.GetFullPath(mediaSeederRoot);
        var videoIds = new HashSet<string>(StringComparer.Ordinal);
        var regular = 0;
        var shorts = 0;
        long totalSize = 0;
        var categories = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var video in videos.Videos)
        {
            var prefix = $"videos.json [{video.Id}]";
            if (!VideoIdPattern.IsMatch(video.Id))
                result.AddError($"{prefix}: некорректный id");
            if (!videoIds.Add(video.Id))
                result.AddError($"{prefix}: дублирующийся id");

            if (video.ContentType is not ("Video" or "Short"))
                result.AddError($"{prefix}: contentType должен быть Video или Short");

            if (string.IsNullOrWhiteSpace(video.Title) || video.Title.Length > 200)
                result.AddError($"{prefix}: некорректный title");
            if (video.Description.Length > 5000)
                result.AddError($"{prefix}: описание длиннее 5000 символов");
            if (string.IsNullOrWhiteSpace(video.Category))
                result.AddError($"{prefix}: не указана категория");
            if (!creatorIds.Contains(video.AuthorId))
                result.AddError($"{prefix}: authorId '{video.AuthorId}' отсутствует в creators.json");

            if (video.FileSizeBytes <= 0)
                result.AddError($"{prefix}: fileSizeBytes должен быть больше 0");
            if (video.Metadata.SizeBytes != video.FileSizeBytes)
                result.AddError($"{prefix}: metadata.sizeBytes не совпадает с fileSizeBytes");
            if (video.Metadata.DurationSeconds <= 0 || video.Metadata.Width <= 0 || video.Metadata.Height <= 0)
                result.AddError($"{prefix}: некорректные метаданные (duration/width/height)");
            if (video.Metadata.Orientation is not ("landscape" or "portrait" or "square"))
                result.AddError($"{prefix}: некорректная ориентация '{video.Metadata.Orientation}'");
            if (video.Metadata.Format is not ("webm" or "mp4" or "mov" or "mkv"))
                result.AddError($"{prefix}: неподдерживаемый формат '{video.Metadata.Format}'");
            if (string.IsNullOrWhiteSpace(video.Metadata.VideoCodec))
                result.AddError($"{prefix}: не указан videoCodec");

            if (video.ContentType == "Short")
            {
                shorts++;
                if (video.Metadata.DurationSeconds > 180)
                    result.AddError($"{prefix}: Shorts длиннее 180 секунд");
                if (video.Metadata.Height <= video.Metadata.Width)
                    result.AddError($"{prefix}: Shorts должен быть вертикальным");
            }
            else if (video.ContentType == "Video")
            {
                regular++;
                if (video.Metadata.DurationSeconds < 60 || video.Metadata.DurationSeconds > 300)
                    result.AddError($"{prefix}: обычное видео должно быть 60–300 секунд");
            }

            if (string.IsNullOrWhiteSpace(video.Source.Name) ||
                string.IsNullOrWhiteSpace(video.Source.PageUrl) ||
                string.IsNullOrWhiteSpace(video.Source.License) ||
                string.IsNullOrWhiteSpace(video.Source.Attribution))
            {
                result.AddError($"{prefix}: не заполнены поля source (источник/лицензия/атрибуция)");
            }

            totalSize += video.FileSizeBytes;
            categories[video.Category] = categories.TryGetValue(video.Category, out var count) ? count + 1 : 1;

            ValidateFileReference(video, rootFull, result);
        }

        if (regular != ExpectedRegular)
            result.AddWarning($"videos.json: обычных видео {regular}, ожидалось {ExpectedRegular}");
        if (shorts != ExpectedShorts)
            result.AddWarning($"videos.json: Shorts {shorts}, ожидалось {ExpectedShorts}");

        if (batch.Counts.Creators != creators.Creators.Count)
            result.AddError("seed-batch.json: counts.creators не совпадает с creators.json");
        if (batch.Counts.RegularVideos != regular)
            result.AddError("seed-batch.json: counts.regularVideos не совпадает с videos.json");
        if (batch.Counts.Shorts != shorts)
            result.AddError("seed-batch.json: counts.shorts не совпадает с videos.json");
        if (batch.Counts.TotalVideos != videos.Videos.Count)
            result.AddError("seed-batch.json: counts.totalVideos не совпадает с videos.json");
        if (batch.TotalSizeBytes != totalSize)
            result.AddError("seed-batch.json: totalSizeBytes не совпадает с суммой размеров видео");
        if (batch.Files.Creators != "data/manifests/creators.json")
            result.AddError("seed-batch.json: files.creators должен быть data/manifests/creators.json");
        if (batch.Files.Videos != "data/manifests/videos.json")
            result.AddError("seed-batch.json: files.videos должен быть data/manifests/videos.json");
        if (batch.Categories.Count != categories.Count ||
            categories.Any(pair => !batch.Categories.TryGetValue(pair.Key, out var value) || value != pair.Value))
        {
            result.AddError("seed-batch.json: categories не совпадает с распределением в videos.json");
        }
    }

    private static void ValidateFileReference(VideoEntry video, string rootFull, ValidationResult result)
    {
        var prefix = $"videos.json [{video.Id}]";
        var file = video.File.Replace('\\', '/');
        if (Path.IsPathRooted(file) || file.Contains("..", StringComparison.Ordinal))
        {
            result.AddError($"{prefix}: путь к файлу должен быть относительным и без '..'");
            return;
        }

        if (!MediaFilePattern.IsMatch(file))
        {
            result.AddError($"{prefix}: некорректный путь к файлу '{video.File}'");
            return;
        }

        var expectedFolder = video.ContentType == "Short" ? "shorts" : "videos";
        if (!file.StartsWith($"data/media/{expectedFolder}/", StringComparison.Ordinal))
        {
            result.AddError($"{prefix}: файл {video.ContentType} должен лежать в data/media/{expectedFolder}/");
        }

        var fullPath = Path.GetFullPath(Path.Combine(rootFull, file));
        if (!fullPath.StartsWith(rootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            result.AddError($"{prefix}: путь выходит за пределы MediaSeeder");
            return;
        }

        if (!File.Exists(fullPath))
        {
            result.AddError($"{prefix}: файл не найден: {video.File}");
            return;
        }

        var actualSize = new FileInfo(fullPath).Length;
        if (actualSize != video.FileSizeBytes)
        {
            result.AddError($"{prefix}: размер файла {actualSize} не совпадает с манифестом ({video.FileSizeBytes})");
        }
    }

    public static void ValidateCategoriesAgainstDatabase(
        LoadedManifests manifests,
        IReadOnlySet<string> databaseCategories,
        ValidationResult result)
    {
        foreach (var video in manifests.Videos.Videos)
        {
            if (!databaseCategories.Contains(video.Category))
            {
                result.AddError($"videos.json [{video.Id}]: категория '{video.Category}' отсутствует в БД");
            }
        }
    }
}
