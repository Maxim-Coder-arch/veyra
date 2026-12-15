using Backend.MockData;
using Backend.Models;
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

        [HttpGet("video/{videoId}")]
        public List<VideoReaction> GetByVideoId(Guid videoId)
        {
            return VideoReactionData.GetMockReactions()
                .Where(r => r.VideoId == videoId)
                .ToList();
        }
    }
}
