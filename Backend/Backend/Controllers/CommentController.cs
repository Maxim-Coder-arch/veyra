using Backend.Application.Contracts.Comments;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CommentController : ControllerBase
{
    private readonly CommentHelper _commentHelper;

    public CommentController(CommentHelper commentHelper)
    {
        _commentHelper = commentHelper;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        Application.Common.OperationResult<List<CommentResponse>> result = await _commentHelper.GetAllAsync();

        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create([FromBody] CreateCommentRequest request)
    {
        Guid? userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        Application.Common.OperationResult<CommentResponse> result = await _commentHelper.CreateAsync(request, userId.Value);

        return result.ToActionResult();
    }
}
