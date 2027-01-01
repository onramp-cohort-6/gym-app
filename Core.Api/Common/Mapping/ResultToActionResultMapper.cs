using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Responses;
using Core.Application.Common;

namespace Core.Api.Common.Mapping;

public static class ResultToActionResultMapper
{
    public static IActionResult ToActionResult(this ControllerBase controller, Result result, string? successMessage = null)
    {
        if (result.IsSuccess)
        {
            return controller.Ok(new BaseResponse
            {
                Status = true,
                Message = successMessage ?? Result.DefaultSuccessMessage,
                Errors = null,
                Error = null
            });
        }

        return controller.ToErrorActionResult(result.Error);
    }

    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result, string? successMessage = null)
    {
        if (result.IsSuccess)
        {
            return controller.Ok(new BaseResponse<T>
            {
                Status = true,
                Message = successMessage ?? Result.DefaultSuccessMessage,
                Error = null,
                Errors = null,
                Payload = result.Value
            });
        }

        return controller.ToErrorActionResult(result.Error);
    }

    private static IActionResult ToErrorActionResult(this ControllerBase controller, Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            ErrorType.ServiceUnavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        return controller.StatusCode(statusCode, new BaseResponse
        {
            Status = false,
            Message = error.Message,
            Errors = error.FieldErrors,
            Error = error
        });
    }
}
