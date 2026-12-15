using Backend.MockData;
using Backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VideoController: ControllerBase
    {
        [HttpGet]
        public List<Video> GetAll()
        {
            return VideoData.GetMockVideos();
        }

        [HttpGet("{id}")]
        public ActionResult<Video> GetById(Guid id)
        {
            var video = VideoData.GetMockVideos().FirstOrDefault(v => v.Id == id);
            if (video == null) return NotFound();

            return Ok(video);
        }

        [HttpPost]
        public ActionResult<Video> Create([FromBody] Video video)
        {
            var videos = VideoData.GetMockVideos();
            video.Id = Guid.NewGuid();
            video.CreatedAt = DateTime.UtcNow;
            video.ViewsCount = 0;

            videos.Add(video);
            return Ok(video);
        }

        [HttpPut("{id}")]
        public ActionResult<Video> Update(Guid id, [FromBody] Video updatedVideo)
        {
            var videos = VideoData.GetMockVideos();
            var video = videos.FirstOrDefault(v => v.Id == id);
            if (video == null) return NotFound();

            video.Title = updatedVideo.Title;
            video.Description = updatedVideo.Description;
            video.VideoUrl = updatedVideo.VideoUrl;
            video.ThumbnaiUrl = updatedVideo.ThumbnaiUrl;
            video.AuthorId = updatedVideo.AuthorId;
            video.CategoryId = updatedVideo.CategoryId;
            video.ViewsCount = updatedVideo.ViewsCount;

            return Ok(video);
        }

        [HttpDelete("{id}")]
        public ActionResult Delete(Guid id)
        {
            var videos = VideoData.GetMockVideos();
            var video = videos.FirstOrDefault(v => v.Id == id);
            if (video == null) return NotFound();

            videos.Remove(video);
            return Ok();
        }
    }
}
