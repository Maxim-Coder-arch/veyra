using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Backend.Domain.Entities;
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
    public async Task<IActionResult> Create([FromBody] Comment comment)
    {
        var result = await _commentHelper.CreateAsync(comment);
        return result.ToActionResult();
    }
}
