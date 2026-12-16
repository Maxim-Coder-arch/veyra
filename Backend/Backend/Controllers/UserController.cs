using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.MockData;
using Backend.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public UserController(ApplicationDbContext context)
        {
             _context = context; 
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var users = await _context.User.Include(u => u.Channel).ToListAsync();
            return Ok(users);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var user = await _context.User.Include(u => u.Channel).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            return Ok(user);
        }

    }
}