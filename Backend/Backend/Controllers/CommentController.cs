using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.MockData;
using Backend.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CommentController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CommentController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var comments = await _context.Comments.ToListAsync();
            return Ok(comments);
        }



        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Comment comment) 
        {
            comment.Id = Guid.NewGuid();
            comment.CreatedAt = DateTime.UtcNow;
            comment.UpdatedAt = null;

            _context.Comments.Add(comment);
            await _context.SaveChangesAsync();

            return Ok(comment);

        }
    }
}

