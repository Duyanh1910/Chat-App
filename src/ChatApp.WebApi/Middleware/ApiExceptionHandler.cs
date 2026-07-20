using ChatApp.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.WebApi.Middleware;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            InvalidRequestException invalidRequestException =>
                (StatusCodes.Status400BadRequest, "Invalid request", invalidRequestException.Message),
            ForbiddenOperationException forbiddenOperationException =>
                (StatusCodes.Status403Forbidden, "Forbidden", forbiddenOperationException.Message),
            ResourceNotFoundException notFoundException =>
                (StatusCodes.Status404NotFound, "Resource not found", notFoundException.Message),
            ResourceConflictException conflictException =>
                (StatusCodes.Status409Conflict, "Resource conflict", conflictException.Message),
            DbUpdateConcurrencyException =>
                (StatusCodes.Status409Conflict, "Concurrency conflict", "The resource was changed by another request. Reload it and try again."),
            DbUpdateException =>
                (StatusCodes.Status409Conflict, "Database conflict", "The requested change conflicts with the current data."),
            _ => (0, string.Empty, string.Empty)
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Handled API exception with status code {StatusCode}", statusCode);

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path
            },
            cancellationToken);

        return true;
    }
}
