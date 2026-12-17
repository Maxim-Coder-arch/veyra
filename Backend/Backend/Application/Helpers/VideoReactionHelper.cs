using Backend.Application.Common;
using Backend.Domain.Entities;
using Backend.Infrastructure.MockData;

namespace Backend.Application.Helpers;

public class VideoReactionHelper
{
    public OperationResult<List<VideoReaction>> GetAll()
    {
        List<VideoReaction> reactions = VideoReactionData.GetMockReactions();

        return OperationResult<List<VideoReaction>>.Success(reactions);
    }

    public OperationResult<VideoReaction> GetById(Guid id)
    {
        VideoReaction? reaction = VideoReactionData.GetMockReactions().FirstOrDefault(r => r.Id == id);

        if (reaction == null)
        {
            return OperationResult<VideoReaction>.NotFound();
        }

        return OperationResult<VideoReaction>.Success(reaction);
    }

    public OperationResult<List<VideoReaction>> GetByVideoId(Guid videoId)
    {
        List<VideoReaction> reactions = VideoReactionData.GetMockReactions().Where(r => r.VideoId == videoId).ToList();

        return OperationResult<List<VideoReaction>>.Success(reactions);
    }

    public OperationResult<VideoReaction> Create(VideoReaction reaction)
    {
        List<VideoReaction> reactions = VideoReactionData.GetMockReactions();

        VideoReaction? existing = reactions.FirstOrDefault(r => r.UserId == reaction.UserId && r.VideoId == reaction.VideoId);

        if (existing != null)
        {
            existing.IsLike = reaction.IsLike;

            existing.CreatedAt = DateTime.UtcNow;

            return OperationResult<VideoReaction>.Success(existing);
        }

        reaction.Id = Guid.NewGuid();

        reaction.CreatedAt = DateTime.UtcNow;

        reactions.Add(reaction);

        return OperationResult<VideoReaction>.Success(reaction);
    }

    public OperationResult<VideoReaction> Update(Guid id, VideoReaction updatedReaction)
    {
        List<VideoReaction> reactions = VideoReactionData.GetMockReactions();

        VideoReaction? reaction = reactions.FirstOrDefault(r => r.Id == id);

        if (reaction == null)
        {
            return OperationResult<VideoReaction>.NotFound();
        }

        reaction.IsLike = updatedReaction.IsLike;

        reaction.UserId = updatedReaction.UserId;

        reaction.VideoId = updatedReaction.VideoId;

        return OperationResult<VideoReaction>.Success(reaction);
    }

    public OperationResult Delete(Guid id)
    {
        List<VideoReaction> reactions = VideoReactionData.GetMockReactions();

        VideoReaction? reaction = reactions.FirstOrDefault(r => r.Id == id);

        if (reaction == null)
        {
            return OperationResult.NotFound();
        }

        reactions.Remove(reaction);

        return OperationResult.Success();
    }
}
