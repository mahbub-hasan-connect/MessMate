using MessMate.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.ExceptionHandling;

/// <summary>
/// Turns Application-layer exceptions into the right HTTP status with a ProblemDetails body:
/// <see cref="NotFoundException"/> → 404, <see cref="ForbiddenAccessException"/> → 403.
/// </summary>
/// <param name="problemDetailsService">Writes responses in the RFC 9457 ProblemDetails format.</param>
internal sealed class ApplicationExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ForbiddenAccessException => (StatusCodes.Status403Forbidden, "Not allowed"),
            _ => (0, string.Empty),
        };

        if (status == 0)
        {
            return false; // Not ours: let the next handler (or the default 500) deal with it.
        }

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = exception.Message,
            },
        });
    }
}
