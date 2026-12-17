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
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        Application.Common.OperationResult<List<Application.Contracts.Users.UserResponse>> result = await _userHelper.GetAllAsync();

        return result.ToActionResult();
    }

    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        Application.Common.OperationResult<Application.Contracts.Users.UserResponse> result = await _userHelper.GetByIdAsync(id);

        return result.ToActionResult();
    }
}
