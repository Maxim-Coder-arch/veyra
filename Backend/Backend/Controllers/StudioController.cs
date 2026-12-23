using Backend.Application.Studio;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/studio")]
public partial class StudioController : ControllerBase
{
    [HttpGet("content")]
    public async Task<IActionResult> GetContent([FromServices] StudioContentService service, CancellationToken token)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        return (await service.ReadAsync(ownerId, token)).ToActionResult();
    }
}
