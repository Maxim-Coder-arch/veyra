using Backend.MockData;
using Backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        [HttpGet]
        public List<User> GetAll()
        {
            return UserData.GetMockUsers();
        }

        [HttpGet("{id:guid}")]
        public ActionResult<User> GetById(Guid id)
        {
            var user = UserData.GetMockUsers().FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            return Ok(user);
        }

        [HttpPost]
        public ActionResult<User> Create([FromBody] User user)
        {
            var users = UserData.GetMockUsers();
            user.Id = Guid.NewGuid();
            user.CreatedAt = DateTime.UtcNow;
            users.Add(user);

            return Ok(user);
        }

        [HttpPut("{id:guid}")]
        public ActionResult<User> Update(Guid id, [FromBody] User updatedUser)
        {
            var users = UserData.GetMockUsers();
            var user = users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            user.Username = updatedUser.Username;
            user.DisplayName = updatedUser.DisplayName;
            user.Email = updatedUser.Email;
            user.AvatarUrl = updatedUser.AvatarUrl;
            user.Description = updatedUser.Description;
            user.Role = updatedUser.Role;
            user.Status = updatedUser.Status;
            user.IsEmailVerified = updatedUser.IsEmailVerified;
            user.UpdatedAt = DateTime.UtcNow;

            return Ok(user);
        }

        [HttpDelete("{id:guid}")]
        public ActionResult Delete(Guid id)
        {
            var users = UserData.GetMockUsers();
            var user = users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            users.Remove(user);
            return Ok();
        }
    }
}