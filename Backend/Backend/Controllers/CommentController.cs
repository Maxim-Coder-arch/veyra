using Backend.Application.Contracts.Comments;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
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
    public async Task<IActionResult> GetAll()
    {
        var result = await _commentHelper.GetAllAsync();
        return result.ToActionResult();
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCommentRequest request)
    {
        var result = await _commentHelper.CreateAsync(request);
        return result.ToActionResult();
    }
}
