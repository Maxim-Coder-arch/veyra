using Backend.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers.Extensions;

public static class OperationResultExtensions
{
    public static IActionResult ToActionResult(this OperationResult result)
    {
        return result.Status switch
        {
            OperationStatus.Success => result.Message is null
                ? new OkResult()
                : new OkObjectResult(new { Message = result.Message }),
            OperationStatus.BadRequest => new BadRequestObjectResult(result.Message),
            OperationStatus.Unauthorized => new UnauthorizedObjectResult(result.Message),
            OperationStatus.NotFound => result.Message is null
                ? new NotFoundResult()
                : new NotFoundObjectResult(result.Message),
            OperationStatus.Conflict => new ConflictObjectResult(result.Message),
            OperationStatus.ServiceUnavailable => new ObjectResult(result.Message)
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            },
            _ => new StatusCodeResult(StatusCodes.Status500InternalServerError)
        };
    }

    public static IActionResult ToActionResult<T>(this OperationResult<T> result)
    {
        return result.Status switch
        {
            OperationStatus.Success => new OkObjectResult(result.Data),
            OperationStatus.Created => new ObjectResult(result.Data)
            {
                StatusCode = StatusCodes.Status201Created
            },
            OperationStatus.BadRequest => new BadRequestObjectResult(result.Message),
            OperationStatus.Unauthorized => new UnauthorizedObjectResult(result.Message),
            OperationStatus.NotFound => result.Message is null
                ? new NotFoundResult()
                : new NotFoundObjectResult(result.Message),
            OperationStatus.Conflict => new ConflictObjectResult(result.Message),
            OperationStatus.ServiceUnavailable => new ObjectResult(result.Message)
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            },
            _ => new StatusCodeResult(StatusCodes.Status500InternalServerError)
        };
    }
}
