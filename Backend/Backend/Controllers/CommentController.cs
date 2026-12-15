using Backend.MockData;
using Backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CommentController : ControllerBase
    {
        [HttpGet]
        public List<Comment> GetAll()
        {
            return CommentData.GetMockComments();
        }

        [HttpGet("{id}")]
        public ActionResult<Comment> GetById(Guid id)
        {
            var comment = CommentData.GetMockComments().FirstOrDefault(c => c.Id == id);
            if (comment == null) return NotFound();

            return Ok(comment);
        }

        [HttpPost]
        public ActionResult<Comment> Create([FromBody] Comment comment)
        {
            var comments = CommentData.GetMockComments();
            comment.Id = Guid.NewGuid();
            comment.CreatedAt = DateTime.UtcNow;
            comment.UpdatedAt = null;

            comments.Add(comment);
            return Ok(comment);
        }

        [HttpPut("{id}")]
        public ActionResult<Comment> Update(Guid id, [FromBody] Comment updatedComment)
        {
            var comments = CommentData.GetMockComments();
            var comment = comments.FirstOrDefault(c => c.Id == id);
            if (comment == null) return NotFound();

            comment.Text = updatedComment.Text;
            comment.AuthorId = updatedComment.AuthorId;
            comment.VideoId = updatedComment.VideoId;
            comment.UpdatedAt = DateTime.UtcNow;

            return Ok(comment);
        }

        [HttpDelete("{id}")]
        public ActionResult Delete(Guid id)
        {
            var comments = CommentData.GetMockComments();
            var comment = comments.FirstOrDefault(c => c.Id == id);
            if (comment == null) return NotFound();

            comments.Remove(comment);
            return Ok();
        }
    }
}

