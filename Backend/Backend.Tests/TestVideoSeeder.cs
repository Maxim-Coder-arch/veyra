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
        DateTime? createdAt = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var channelId = await db.Channels
            .Where(c => c.UserId == authorId)
            .Select(c => c.Id)
            .FirstAsync();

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
            ContentType = VideoContentType.Video,
            Status = status,
            Visibility = visibility,
            ViewsCount = 0,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };

        db.Videos.Add(video);
        await db.SaveChangesAsync();
        return video.Id;
    }
}
