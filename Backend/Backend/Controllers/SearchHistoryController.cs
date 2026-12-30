using Backend.Application.Search;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/search/history")]
public sealed class SearchHistoryController(SearchHistory history) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken token)
    {
        if (User.GetUserId() is not Guid userId) return Unauthorized();
        return (await history.ReadAsync(userId, token)).ToActionResult();
    }

    [HttpDelete("{id}")]
    public Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken token) => RemoveAsync(id, token);

    [HttpDelete]
    public Task<IActionResult> Clear(CancellationToken token) => RemoveAsync(null, token);

    private async Task<IActionResult> RemoveAsync(Guid? id, CancellationToken token)
    {
        if (User.GetUserId() is not Guid userId) return Unauthorized();
        return (await history.DeleteAsync(userId, id, token)).ToActionResult();
    }
}
