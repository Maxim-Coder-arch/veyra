using Backend.Application.Common;
using Backend.Application.Contracts.VideoReactions;
using Backend.Domain.Entities;
using Backend.Infrastructure.MockData;

namespace Backend.Application.Helpers;

public class VideoReactionHelper
{
    // Список реакций статический и общий для всех запросов, поэтому
    // любой доступ к нему выполняется под одной блокировкой.
    private static readonly object SyncRoot = new();

    public OperationResult<List<VideoReactionResponse>> GetAll()
    {
        lock (SyncRoot)
        {
            var reactions = VideoReactionData.GetMockReactions()
                .Select(ToResponse)
                .ToList();

            return OperationResult<List<VideoReactionResponse>>.Success(reactions);
        }
    }

    public OperationResult<VideoReactionResponse> GetById(Guid id)
    {
        lock (SyncRoot)
        {
            var reaction = VideoReactionData.GetMockReactions()
                .FirstOrDefault(r => r.Id == id);

            if (reaction == null)
            {
                return OperationResult<VideoReactionResponse>.NotFound();
            }

            return OperationResult<VideoReactionResponse>.Success(ToResponse(reaction));
        }
    }

    public OperationResult<List<VideoReactionResponse>> GetByVideoId(Guid videoId)
    {
        lock (SyncRoot)
        {
            var reactions = VideoReactionData.GetMockReactions()
                .Where(r => r.VideoId == videoId)
                .Select(ToResponse)
                .ToList();

            return OperationResult<List<VideoReactionResponse>>.Success(reactions);
        }
    }

    public OperationResult<VideoReactionResponse> Create(CreateVideoReactionRequest request, Guid userId)
    {
        if (request.VideoId is not { } videoId || videoId == Guid.Empty || request.IsLike is not { } isLike)
        {
            return OperationResult<VideoReactionResponse>.BadRequest("екорректные данные реакции");
        }

        lock (SyncRoot)
        {
            var reactions = VideoReactionData.GetMockReactions();

            var existing = reactions.FirstOrDefault(r =>
                r.UserId == userId && r.VideoId == videoId);

            if (existing != null)
            {
                existing.IsLike = isLike;
                existing.CreatedAt = DateTime.UtcNow;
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

            reactions.Add(reaction);

            return OperationResult<VideoReactionResponse>.Created(ToResponse(reaction));
        }
    }

    public OperationResult<VideoReactionResponse> Update(Guid id, UpdateVideoReactionRequest request, Guid userId)
    {
        if (request.IsLike is not { } isLike)
        {
            return OperationResult<VideoReactionResponse>.BadRequest("екорректные данные реакции");
        }

        lock (SyncRoot)
        {
            var reaction = VideoReactionData.GetMockReactions()
                .FirstOrDefault(r => r.Id == id);

            // ужую реакцию не отличаем от несуществующей, чтобы не раскрывать её наличие.
            if (reaction == null || reaction.UserId != userId)
            {
                return OperationResult<VideoReactionResponse>.NotFound();
            }

            // енять можно только тип реакции: UserId и VideoId остаются прежними.
            reaction.IsLike = isLike;

            return OperationResult<VideoReactionResponse>.Success(ToResponse(reaction));
        }
    }

    public OperationResult Delete(Guid id, Guid userId)
    {
        lock (SyncRoot)
        {
            var reactions = VideoReactionData.GetMockReactions();
            var reaction = reactions.FirstOrDefault(r => r.Id == id);

            if (reaction == null || reaction.UserId != userId)
            {
                return OperationResult.NotFound();
            }

            reactions.Remove(reaction);
            return OperationResult.Success();
        }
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