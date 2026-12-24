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
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _commentHelper.GetAllAsync(cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _commentHelper.CreateAsync(request, userId.Value, cancellationToken);
        return result.ToActionResult();
    }
}
