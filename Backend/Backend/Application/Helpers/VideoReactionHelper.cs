using Backend.Application.Common;
using Backend.Application.Contracts.VideoReactions;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class VideoReactionHelper
{
    private readonly ApplicationDbContext _context;

    public VideoReactionHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<List<VideoReactionResponse>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var reactions = await _context.VideoReactions
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return OperationResult<List<VideoReactionResponse>>.Success(
            reactions.Select(ToResponse).ToList());
    }

    public async Task<OperationResult<VideoReactionResponse>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var reaction = await _context.VideoReactions
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (reaction == null)
        {
            return OperationResult<VideoReactionResponse>.NotFound();
        }

        return OperationResult<VideoReactionResponse>.Success(ToResponse(reaction));
    }

    public async Task<OperationResult<List<VideoReactionResponse>>> GetByVideoIdAsync(
        Guid videoId,
        CancellationToken cancellationToken = default)
    {
        var reactions = await _context.VideoReactions
            .AsNoTracking()
            .Where(r => r.VideoId == videoId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return OperationResult<List<VideoReactionResponse>>.Success(
            reactions.Select(ToResponse).ToList());
    }

    public async Task<OperationResult<VideoReactionResponse>> CreateAsync(
        CreateVideoReactionRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (request.VideoId is not { } videoId || videoId == Guid.Empty || request.IsLike is not { } isLike)
        {
            return OperationResult<VideoReactionResponse>.BadRequest("некорректные данные реакции");
        }

        var video = await _context.Videos
            .AsNoTracking()
            .Where(v => v.Id == videoId)
            .Select(v => new
            {
                v.AuthorId,
                v.Status,
                v.Visibility,
                IsHiddenAuthor = v.Author != null &&
                                 v.Author.PrivacySettings != null &&
                                 !v.Author.PrivacySettings.IsProfilePublic
            })
            .FirstOrDefaultAsync(cancellationToken);

        // Реагировать можно только на доступное пользователю видео:
        // Public/Unlisted в статусе Ready — всем, Private и неготовые — только владельцу.
        // Недоступное видео неотличимо от несуществующего.
        var isOwner = video != null && video.AuthorId == userId;
        if (video == null ||
            (!isOwner && (video.IsHiddenAuthor || !VideoHelper.CanAccess(video.Status, video.Visibility, isOwner))))
        {
            return OperationResult<VideoReactionResponse>.NotFound("Видео не найдено");
        }

        var existing = await _context.VideoReactions
            .FirstOrDefaultAsync(r => r.UserId == userId && r.VideoId == videoId, cancellationToken);

        if (existing != null)
        {
            existing.IsLike = isLike;
            existing.CreatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return OperationResult<VideoReactionResponse>.Success(ToResponse(existing));
        }

        // Id, UserId и CreatedAt задаёт только сервер.
        var reaction = new VideoReaction
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            VideoId = videoId,
            IsLike = isLike,
            CreatedAt = DateTime.UtcNow
        };

        _context.VideoReactions.Add(reaction);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Параллельный запрос успел создать реакцию — уникальный индекс (UserId, VideoId) не даст дубль.
            return OperationResult<VideoReactionResponse>.Conflict("Реакция уже существует");
        }

        return OperationResult<VideoReactionResponse>.Created(ToResponse(reaction));
    }

    public async Task<OperationResult<VideoReactionResponse>> UpdateAsync(
        Guid id,
        UpdateVideoReactionRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (request.IsLike is not { } isLike)
        {
            return OperationResult<VideoReactionResponse>.BadRequest("некорректные данные реакции");
        }

        var reaction = await _context.VideoReactions
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        // чужую реакцию не отличаем от несуществующей, чтобы не раскрывать её наличие.
        if (reaction == null || reaction.UserId != userId)
        {
            return OperationResult<VideoReactionResponse>.NotFound();
        }

        // менять можно только тип реакции: UserId и VideoId остаются прежними.
        reaction.IsLike = isLike;
        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult<VideoReactionResponse>.Success(ToResponse(reaction));
    }

    public async Task<OperationResult> DeleteAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var reaction = await _context.VideoReactions
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (reaction == null || reaction.UserId != userId)
        {
            return OperationResult.NotFound();
        }

        _context.VideoReactions.Remove(reaction);
        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult.Success();
    }

    private static VideoReactionResponse ToResponse(VideoReaction reaction)
    {
        return new VideoReactionResponse
        {
            Id = reaction.Id,
            VideoId = reaction.VideoId,
            IsLike = reaction.IsLike,
            CreatedAt = reaction.CreatedAt
        };
    }
}
