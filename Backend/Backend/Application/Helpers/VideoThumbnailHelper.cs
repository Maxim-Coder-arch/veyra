using Backend.Application.Common;
using Backend.Application.Contracts.Videos;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Helpers;

public class VideoThumbnailHelper(
    ApplicationDbContext context,
    VideoHelper videoHelper,
    IMediaStorage storage,
    ILogger<VideoThumbnailHelper> logger)
{
    public const int MaxSizeBytes = 3 * 1024 * 1024;
    private const int MaxSourceDimension = 4096;
    private const int MaxWidth = 1920;
    private const int MaxHeight = 1080;

    public async Task<OperationResult<MediaFile>> GetAsync(
        Guid videoId, Guid? viewerId, CancellationToken cancellationToken)
    {
        var thumbnail = await videoHelper.AccessibleVideos(viewerId)
            .Where(video => video.Id == videoId)
            .Select(video => new { video.CustomThumbnailKey, video.GeneratedThumbnailKey })
            .FirstOrDefaultAsync(cancellationToken);

        if (thumbnail == null)
        {
            return OperationResult<MediaFile>.NotFound();
        }

        try
        {
            var image = await OpenImageAsync(thumbnail.CustomThumbnailKey, cancellationToken)
                ?? await OpenImageAsync(thumbnail.GeneratedThumbnailKey, cancellationToken);
            return image == null ? OperationResult<MediaFile>.NotFound() : OperationResult<MediaFile>.Success(image);
        }
        catch (MediaStorageException)
        {
            return OperationResult<MediaFile>.ServiceUnavailable("Хранилище обложек временно недоступно");
        }
    }

    public async Task<OperationResult<VideoResponse>> SaveAsync(
        Guid videoId, Guid userId, byte[] input, CancellationToken cancellationToken)
    {
        var video = await FindOwnedVideoAsync(videoId, userId, cancellationToken);
        if (video == null)
        {
            return OperationResult<VideoResponse>.NotFound();
        }

        if (input.Length == 0 || input.Length > MaxSizeBytes)
        {
            return OperationResult<VideoResponse>.BadRequest("Выберите изображение размером до 3 МБ");
        }

        var contentType = ImageProcessingHelper.DetectContentType(input);
        if (contentType is null)
        {
            return OperationResult<VideoResponse>.BadRequest(ImageProcessingHelper.SupportedFormatsMessage);
        }

        var image = ImageProcessingHelper.Reencode(input, contentType, MaxSourceDimension, MaxWidth, MaxHeight, maxFrames: 1);
        if (image is null || image.Length > MaxSizeBytes)
        {
            return OperationResult<VideoResponse>.BadRequest("Не удалось обработать изображение. Выберите другую обложку");
        }

        var extension = contentType switch
        {
            "image/jpeg" => "jpg",
            "image/png" => "png",
            _ => "webp"
        };
        var newKey = $"videos/{videoId}/thumbnail/custom-{Guid.NewGuid():N}.{extension}";
        var oldKey = video.CustomThumbnailKey;

        try
        {
            await using var stream = new MemoryStream(image, writable: false);
            await storage.SaveAsync(newKey, stream, contentType, cancellationToken);
        }
        catch (MediaStorageException)
        {
            await TryDeleteAsync(newKey);
            return OperationResult<VideoResponse>.ServiceUnavailable("Не удалось загрузить новую обложку");
        }
        catch (OperationCanceledException)
        {
            await TryDeleteAsync(newKey);
            throw;
        }

        video.CustomThumbnailKey = newKey;
        try
        {
            // Выполняем смену ссылки даже при разрыве HTTP-запроса после сохранения файла.
            await context.SaveChangesAsync(CancellationToken.None);
        }
        catch (DbUpdateConcurrencyException)
        {
            await TryDeleteAsync(newKey);
            return OperationResult<VideoResponse>.Conflict("Обложка уже изменилась. Обновите данные видео");
        }
        catch (DbUpdateException error)
        {
            // При потере ответа БД commit мог пройти. Не удаляем объект, который уже может использоваться.
            logger.LogError(error, "Could not confirm thumbnail persistence for video {VideoId}", videoId);
            return OperationResult<VideoResponse>.ServiceUnavailable("Не удалось подтвердить сохранение обложки. Обновите данные видео");
        }

        if (oldKey != video.GeneratedThumbnailKey)
        {
            await TryDeleteAsync(oldKey);
        }
        return OperationResult<VideoResponse>.Success(VideoHelper.ToResponse(video));
    }

    public async Task<OperationResult<VideoResponse>> DeleteAsync(
        Guid videoId, Guid userId, CancellationToken cancellationToken)
    {
        var video = await FindOwnedVideoAsync(videoId, userId, cancellationToken);
        if (video == null)
        {
            return OperationResult<VideoResponse>.NotFound();
        }

        var oldKey = video.CustomThumbnailKey;
        if (oldKey != null)
        {
            video.CustomThumbnailKey = null;

            try
            {
                await context.SaveChangesAsync(CancellationToken.None);
            }
            catch (DbUpdateConcurrencyException)
            {
                return OperationResult<VideoResponse>.Conflict("Обложка уже изменилась. Обновите данные видео");
            }
            catch (DbUpdateException error)
            {
                logger.LogError(error, "Could not confirm thumbnail removal for video {VideoId}", videoId);
                return OperationResult<VideoResponse>.ServiceUnavailable("Не удалось подтвердить удаление обложки. Обновите данные видео");
            }

            if (oldKey != video.GeneratedThumbnailKey)
            {
                await TryDeleteAsync(oldKey);
            }
        }

        return OperationResult<VideoResponse>.Success(VideoHelper.ToResponse(video));
    }

    private Task<Video?> FindOwnedVideoAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.Videos.FirstOrDefaultAsync(video => video.Id == id && video.AuthorId == userId, cancellationToken);

    private async Task<MediaFile?> OpenImageAsync(string? key, CancellationToken cancellationToken)
    {
        if (key == null) return null;
        var file = await storage.OpenReadAsync(key, cancellationToken);
        if (file == null) return null;

        var type = Path.GetExtension(key).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => file.ContentType
        };
        if (type is not ("image/jpeg" or "image/png" or "image/webp"))
        {
            await file.DisposeAsync();
            return null;
        }

        return new MediaFile(file.Content, type, file.Length);
    }

    private async Task TryDeleteAsync(string? key)
    {
        if (key == null) return;

        try
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
        catch (MediaStorageException error)
        {
            logger.LogWarning(error, "Could not clean up unused thumbnail object {ThumbnailKey}", key);
        }
    }
}
