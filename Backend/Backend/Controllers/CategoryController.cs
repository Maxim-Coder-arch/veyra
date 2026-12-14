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
    }
}
