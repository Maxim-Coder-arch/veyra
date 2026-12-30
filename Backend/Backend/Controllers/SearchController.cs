using Backend.Application.Search;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/search")]
public sealed class SearchController(SearchService search) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<SearchResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromQuery] string? q, [FromQuery] string[]? types,
        CancellationToken cancellationToken, [FromQuery] int limit = 10)
    {
        var result = await search.SearchAsync(q, types, limit, cancellationToken, User.GetUserId());
        return result.ToActionResult();
    }
}
