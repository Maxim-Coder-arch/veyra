using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.MockData;
using Backend.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Principal;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChannelController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        public ChannelController(ApplicationDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var channels = await _context.Channels.Include(c => c.User).ToListAsync();
            return Ok(channels);
        }
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var channel = await _context.Channels.Include(c => c.User).FirstOrDefaultAsync(c => c.Id == id);
            if (channel == null) return NotFound();

            return Ok(channel);
        }

    }
}
