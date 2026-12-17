using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoryController : ControllerBase
{
    private readonly CategoryHelper _categoryHelper;

    public CategoryController(CategoryHelper categoryHelper)
    {
        _categoryHelper = categoryHelper;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        Application.Common.OperationResult<List<Application.Contracts.Categories.CategoryResponse>> result = await _categoryHelper.GetAllAsync();

        return result.ToActionResult();
    }
}
