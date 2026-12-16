using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly UserHelper _userHelper;

    public UserController(UserHelper userHelper)
    {
        _userHelper = userHelper;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result = await _userHelper.GetAllAsync();
        return result.ToActionResult();
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _userHelper.GetByIdAsync(id);
        return result.ToActionResult();
    }
}
