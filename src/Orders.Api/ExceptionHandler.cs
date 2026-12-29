using Microsoft.AspNetCore.Diagnostics;
using Orders.Application;
using Orders.Domain;

namespace Orders.Api;

internal sealed class ExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        int? status = exception switch
        {
            OrderNotFoundException => StatusCodes.Status404NotFound,
            InvalidOrderStateException or ConcurrentUpdateException => StatusCodes.Status409Conflict,
            DomainException => StatusCodes.Status400BadRequest,
            BadHttpRequestException badRequest => badRequest.StatusCode,
            _ => null,
        };
        if (status is null)
        {
            return false;
        }

        context.Response.StatusCode = status.Value;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Status = status, Detail = exception.Message },
        });
    }
}
