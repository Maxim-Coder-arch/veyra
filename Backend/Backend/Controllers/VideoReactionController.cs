using Backend.Infrastructure.MockData;
using Backend.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VideoReactionController : ControllerBase
    {
        [HttpGet]
        public List<VideoReaction> GetAll()
        {
            return VideoReactionData.GetMockReactions();
        }

        [HttpGet("{id:guid}")]
        public ActionResult<VideoReaction> GetById(Guid id)
        {
            var reaction = VideoReactionData.GetMockReactions().FirstOrDefault(r => r.Id == id);
            if (reaction == null) return NotFound();

            return Ok(reaction);
        }

        [HttpGet("video/{videoId:guid}")]
        public List<VideoReaction> GetByVideoId(Guid videoId)
        {
            return VideoReactionData.GetMockReactions()
                .Where(r => r.VideoId == videoId)
                .ToList();
        }

        [HttpPost]
        public ActionResult<VideoReaction> Create([FromBody] VideoReaction reaction)
        {
            var reactions = VideoReactionData.GetMockReactions();

            var existing = reactions.FirstOrDefault(r =>
                r.UserId == reaction.UserId && r.VideoId == reaction.VideoId);

            if (existing != null)
            {
                existing.IsLike = reaction.IsLike;
                existing.CreatedAt = DateTime.UtcNow;
                return Ok(existing);
            }

            reaction.Id = Guid.NewGuid();
            reaction.CreatedAt = DateTime.UtcNow;
            reactions.Add(reaction);

            return Ok(reaction);
        }

        [HttpPut("{id:guid}")]
        public ActionResult<VideoReaction> Update(Guid id, [FromBody] VideoReaction updatedReaction)
        {
            var reactions = VideoReactionData.GetMockReactions();
            var reaction = reactions.FirstOrDefault(r => r.Id == id);
            if (reaction == null) return NotFound();

            reaction.IsLike = updatedReaction.IsLike;
            reaction.UserId = updatedReaction.UserId;
            reaction.VideoId = updatedReaction.VideoId;

            return Ok(reaction);
        }

        [HttpDelete("{id:guid}")]
        public ActionResult Delete(Guid id)
        {
            var reactions = VideoReactionData.GetMockReactions();
            var reaction = reactions.FirstOrDefault(r => r.Id == id);
            if (reaction == null) return NotFound();

            reactions.Remove(reaction);
            return Ok();
        }
    }
}
