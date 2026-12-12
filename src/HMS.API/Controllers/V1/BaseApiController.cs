using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    protected static async Task ValidateRequestAsync<T>(IValidator<T> validator, T request, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(request, cancellationToken);
        if (!result.IsValid)
            throw new ValidationAppException(result.Errors.Select(e => e.ErrorMessage));
    }

    protected ActionResult<ApiResponse<T>> SuccessResponse<T>(T data, string message = "Operation completed successfully")
    {
        return Ok(ApiResponse<T>.Ok(data, message, HttpContext.TraceIdentifier));
    }

    protected ActionResult<ApiResponse<T>> CreatedResponse<T>(string actionName, object routeValues, T data, string message = "Resource created successfully")
    {
        return CreatedAtAction(actionName, routeValues, ApiResponse<T>.Ok(data, message, HttpContext.TraceIdentifier));
    }
}
