using BackendSeeder;
using Xunit;

namespace BackendSeeder.Tests;

public class ManifestValidatorTests
{
    [Fact]
    public async Task Valid_manifests_pass_structure_validation()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent(creators: 3, regular: 2, shorts: 1);

        var (manifests, result) = await ManifestValidator.LoadAsync(seeder.Root);

        Assert.NotNull(manifests);
        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        Assert.Contains(result.Warnings, warning => warning.Contains("ожидалось"));
    }

    [Fact]
    public async Task Path_traversal_is_rejected()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent();
        seeder.Videos[0].File = "data/media/videos/../../evil.webm";
        seeder.WriteManifests();

        var (_, result) = await ManifestValidator.LoadAsync(seeder.Root);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("относительным"));
    }

    [Fact]
    public async Task Absolute_path_is_rejected()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent();
        seeder.Videos[0].File = "C:/temp/evil.webm";
        seeder.WriteManifests();

        var (_, result) = await ManifestValidator.LoadAsync(seeder.Root);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("относительным"));
    }

    [Fact]
    public async Task Missing_file_is_reported()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent();
        File.Delete(Path.Combine(seeder.Root, seeder.Videos[0].File));

        var (_, result) = await ManifestValidator.LoadAsync(seeder.Root);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("файл не найден"));
    }

    [Fact]
    public async Task Size_mismatch_is_reported()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent();
        seeder.Videos[0].FileSizeBytes += 1;
        seeder.Videos[0].Metadata.SizeBytes = seeder.Videos[0].FileSizeBytes;
        seeder.WriteManifests();

        var (_, result) = await ManifestValidator.LoadAsync(seeder.Root);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("размер файла"));
    }

    [Fact]
    public async Task Unknown_author_reference_is_reported()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent();
        seeder.Videos[0].AuthorId = "creator-99";
        seeder.WriteManifests();

        var (_, result) = await ManifestValidator.LoadAsync(seeder.Root);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("authorId"));
    }

    [Fact]
    public async Task Duplicate_video_ids_are_reported()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent();
        seeder.Videos[1].Id = seeder.Videos[0].Id;
        seeder.WriteManifests();

        var (_, result) = await ManifestValidator.LoadAsync(seeder.Root);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("дублирующийся id"));
    }

    [Fact]
    public async Task Batch_counters_must_match_manifests()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent();
        var videosPath = Path.Combine(seeder.Root, "data", "manifests", "videos.json");
        var original = File.ReadAllText(videosPath);
        File.WriteAllText(videosPath, original.Replace("\"batchId\": \"test-batch\"", "\"batchId\": \"another-batch\""));

        var (_, result) = await ManifestValidator.LoadAsync(seeder.Root);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("batchId"));
    }

    [Fact]
    public async Task Non_vertical_short_is_rejected()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent();
        seeder.Videos[1].Metadata.Width = 1920;
        seeder.Videos[1].Metadata.Height = 1080;
        seeder.Videos[1].Metadata.Orientation = "landscape";
        seeder.WriteManifests();

        var (_, result) = await ManifestValidator.LoadAsync(seeder.Root);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("вертикальным"));
    }

    [Fact]
    public async Task Unknown_category_is_rejected_against_database()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent();
        var (manifests, result) = await ManifestValidator.LoadAsync(seeder.Root);
        Assert.NotNull(manifests);

        ManifestValidator.ValidateCategoriesAgainstDatabase(
            manifests!,
            new HashSet<string>(new[] { "Путешествия" }),
            result);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("Животные"));
    }

    [Fact]
    public async Task Avatar_and_banner_must_be_null()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent();
        seeder.Creators[0].AvatarUrl = "https://example.invalid/avatar.png";
        seeder.WriteManifests();

        var (_, result) = await ManifestValidator.LoadAsync(seeder.Root);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("аватары"));
    }
}
