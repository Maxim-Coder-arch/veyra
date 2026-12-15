using Backend.MockData;
using Backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChannelController : ControllerBase
    {
        [HttpGet]
        public List<Channel> GetAll()
        {
            return ChannelData.GetMockChannels();
        }

        [HttpGet("{id:guid}")]
        public ActionResult<Channel> GetById(Guid id)
        {
            var channel = ChannelData.GetMockChannels().FirstOrDefault(c => c.Id == id);
            if (channel == null) return NotFound();

            return Ok(channel);
        }

        [HttpGet("slug/{slug}")]
        public ActionResult<Channel> GetBySlug(string slug)
        {
            var channel = ChannelData.GetMockChannels()
                .FirstOrDefault(c => c.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));
            if (channel == null) return NotFound();

            return Ok(channel);
        }

        [HttpPost]
        public ActionResult<Channel> Create([FromBody] Channel channel)
        {
            var channels = ChannelData.GetMockChannels();
            channel.Id = Guid.NewGuid();

            channels.Add(channel);
            return Ok(channel);
        }

        [HttpPut("{id:guid}")]
        public ActionResult<Channel> Update(Guid id, [FromBody] Channel updatedChannel)
        {
            var channels = ChannelData.GetMockChannels();
            var channel = channels.FirstOrDefault(c => c.Id == id);
            if (channel == null) return NotFound();

            channel.UserId = updatedChannel.UserId;
            channel.Name = updatedChannel.Name;
            channel.Slug = updatedChannel.Slug;
            channel.AvatarUrl = updatedChannel.AvatarUrl;

            return Ok(channel);
        }

        [HttpDelete("{id:guid}")]
        public ActionResult Delete(Guid id)
        {
            var channels = ChannelData.GetMockChannels();
            var channel = channels.FirstOrDefault(c => c.Id == id);
            if (channel == null) return NotFound();

            channels.Remove(channel);
            return Ok();
        }
    }
}
