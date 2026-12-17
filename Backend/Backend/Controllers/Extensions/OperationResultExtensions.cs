using Backend.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers.Extensions;

public static class OperationResultExtensions
{
    public static IActionResult ToActionResult(this OperationResult result)
    {
        return result.Status switch
        {
            OperationStatus.Success => BuildSuccessResult(result.Message),

            OperationStatus.BadRequest => new BadRequestObjectResult(result.Message),

            OperationStatus.Unauthorized => new UnauthorizedObjectResult(result.Message),

            OperationStatus.NotFound => BuildNotFoundResult(result.Message),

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

            OperationStatus.NotFound => BuildNotFoundResult(result.Message),

            _ => new StatusCodeResult(StatusCodes.Status500InternalServerError)
        };
    }

    private static IActionResult BuildSuccessResult(string? message)
    {
        if (message is null)
        {
            return new OkResult();
        }

        return new OkObjectResult(new { Message = message });
    }

    private static IActionResult BuildNotFoundResult(string? message)
    {
        if (message is null)
        {
            return new NotFoundResult();
        }

        return new NotFoundObjectResult(message);
    }
}