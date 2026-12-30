using Backend.Application.Search;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/search")]
public sealed class SearchController(SearchService search, SearchSuggestions suggestions) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<SearchResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromQuery] string? q, [FromQuery] string[]? types,
        CancellationToken cancellationToken, [FromQuery] int limit = 10)
    {
        var result = await search.SearchAsync(q, types, limit, cancellationToken, User.GetUserId());
        return result.ToActionResult();
    }

    [HttpGet("suggestions")]
    [ProducesResponseType<IReadOnlyList<SearchSuggestion>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Suggestions([FromQuery] string? q, CancellationToken token)
    {
        var result = await suggestions.GetAsync(User.GetUserId(), q, token);
        return result.ToActionResult();
    }
}
