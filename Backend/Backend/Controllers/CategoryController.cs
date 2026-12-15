using Backend.MockData;
using Backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoryController : ControllerBase
    {
        [HttpGet]
        public List<Category> GetAll()
        {
            return CategoryData.GetMockCategories();
        }

        [HttpGet("{id:guid}")]
        public ActionResult<Category> GetById(Guid id)
        {
            var category = CategoryData.GetMockCategories().FirstOrDefault(c => c.Id == id);
            if (category == null) return NotFound();

            return Ok(category);
        }

        [HttpPost]
        public ActionResult<Category> Create([FromBody] Category category)
        {
            var categories = CategoryData.GetMockCategories();
            category.Id = Guid.NewGuid();

            categories.Add(category);
            return Ok(category);
        }

        [HttpPut("{id:guid}")]
        public ActionResult<Category> Update(Guid id, [FromBody] Category updatedCategory)
        {
            var categories = CategoryData.GetMockCategories();
            var category = categories.FirstOrDefault(c => c.Id == id);
            if (category == null) return NotFound();

            category.Name = updatedCategory.Name;
            category.Description = updatedCategory.Description;

            return Ok(category);
        }

        [HttpDelete("{id:guid}")]
        public ActionResult Delete(Guid id)
        {
            var categories = CategoryData.GetMockCategories();
            var category = categories.FirstOrDefault(c => c.Id == id);
            if (category == null) return NotFound();

            categories.Remove(category);
            return Ok();
        }
    }
}
