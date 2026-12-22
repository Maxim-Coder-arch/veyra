using Backend.Application.Trending;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/trending")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TrendingController(TrendingReadService trending) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Overview([FromQuery] string period = "24h", CancellationToken cancellationToken = default)
    {
        if (TrendingPeriod.Find(period) is not { } parsed)
        {
            return BadRequest(new { message = "Unknown trending period." });
        }

        return Ok(await trending.OverviewAsync(parsed, cancellationToken));
    }

    [HttpGet("{type}")]
    public async Task<IActionResult> Page(
        string type, [FromQuery] string period = "24h", [FromQuery] string? cursor = null,
        CancellationToken cancellationToken = default)
    {
        if (TrendingPeriod.Find(period) is not { } parsed)
        {
            return BadRequest(new { message = "Unknown trending period." });
        }

        TrendingType? lane = type switch
        {
            "videos" => TrendingType.Videos,
            "shorts" => TrendingType.Shorts,
            "authors" => TrendingType.Authors,
            "categories" => TrendingType.Categories,
            _ => null
        };
        if (lane is not { } parsedType)
        {
            return BadRequest(new { message = "Unknown trending type." });
        }

        var after = cursor is null ? null : TrendingCursor.Decode(cursor, parsed, parsedType);
        if ((cursor is not null && after is null) || (cursor is null && Request.Query.ContainsKey("cursor")))
        {
            return BadRequest(new { message = "Invalid trending cursor." });
        }

        var (page, invalidPosition) = await trending
            .GetPageAsync(parsed, parsedType, after, cancellationToken);
        if (invalidPosition)
        {
            return BadRequest(new { message = "Invalid trending cursor." });
        }

        return page is null
            ? StatusCode(StatusCodes.Status410Gone, new { message = "Trending snapshot expired. Restart pagination." })
            : Ok(page);
    }
}
