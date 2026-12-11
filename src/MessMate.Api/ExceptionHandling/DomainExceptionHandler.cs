using MessMate.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.ExceptionHandling;

/// <summary>
/// Turns a <see cref="DomainException"/> (a broken business rule) into a
/// 400 Bad Request with a standard ProblemDetails body, instead of a 500 error.
/// </summary>
/// <param name="problemDetailsService">Writes responses in the RFC 9457 ProblemDetails format.</param>
internal sealed class DomainExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
        {
            return false; // Not ours: let the default handler return 500.
        }

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Business rule violated",
                Detail = domainException.Message
            }
        });
    }
}
