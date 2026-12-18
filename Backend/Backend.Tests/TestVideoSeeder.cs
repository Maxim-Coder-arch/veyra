using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Tests;

/// <summary>
/// Создаёт видео напрямую в тестовой БД. Пользовательское создание видео через API закрыто:
/// исходные файлы загружаются только через Multipart Upload flow.
/// </summary>
internal static class TestVideoSeeder
{
    public static async Task<Guid> SeedVideoAsync(
        WebApplicationFactory<Program> factory,
        Guid authorId,
        Guid categoryId,
        string title = "Video",
        string description = "desc",
        string videoUrl = "https://example.com/video.mp4",
        string? thumbnailUrl = null,
        VideoStatus status = VideoStatus.Ready,
        VideoVisibility visibility = VideoVisibility.Public,
        DateTime? createdAt = null,
        int? durationSeconds = 120,
        VideoContentType contentType = VideoContentType.Video)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var channelId = await db.Channels
            .Where(c => c.UserId == authorId)
            .Select(c => c.Id)
            .FirstAsync();

        var created = createdAt ?? DateTime.UtcNow;
        var video = new Video
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = description,
            VideoUrl = videoUrl,
            ThumbnaiUrl = thumbnailUrl,
            AuthorId = authorId,
            ChannelId = channelId,
            CategoryId = categoryId,
            ContentType = contentType,
            Status = status,
            Visibility = visibility,
            DurationSeconds = durationSeconds,
            PublishedAt = created,
            ViewsCount = 0,
            CreatedAt = created
        };

        db.Videos.Add(video);
        await db.SaveChangesAsync();
        return video.Id;
    }
}
