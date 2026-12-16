using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.MockData;
using Backend.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VideoController: ControllerBase
    {
        private readonly ApplicationDbContext _context;
        public VideoController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var videos = await _context.Videos.Include(v => v.Category).ToListAsync();
            return Ok(videos);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Video video )
        {
            video.Id = Guid.NewGuid();
            video.CreatedAt = DateTime.UtcNow;
            video.ViewsCount = 0;

            _context.Videos.Add(video);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetAll), new { id = video.Id }, video);
        }
    }
}
