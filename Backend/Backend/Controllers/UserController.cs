using Backend.MockData;
using Backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        List<User> users = UserData.GetMockUsers();

        [HttpGet]
        public List<User> GetAll()
        {
            return users;
        }

        [HttpPost]
        public ActionResult<User> Create([FromBody] User user)
        {
            user.Id = Guid.NewGuid();
            user.CreatedAt = DateTime.UtcNow;
            users.Add(user);

            return Ok(user);
        }

        [HttpPut("{id}")]
        public ActionResult<User> Update(Guid id, [FromBody] User updatedUser)
        {
            var user = users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            user.Username = updatedUser.Username;
            user.Email = updatedUser.Email;
            user.AvatarUrl = updatedUser.AvatarUrl;
            user.Role = updatedUser.Role;
            user.Status = updatedUser.Status;
            user.IsEmailVerified = updatedUser.IsEmailVerified;
            user.UpdatedAt = DateTime.UtcNow;

            return Ok(user);
        }

        [HttpDelete("{id}")]
        public ActionResult Delete(Guid id)
        {
            var user = users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            users.Remove(user);
            return Ok();
        }
    }
}
