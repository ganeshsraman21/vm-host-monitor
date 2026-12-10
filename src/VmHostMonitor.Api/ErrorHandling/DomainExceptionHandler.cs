using Microsoft.AspNetCore.Diagnostics;
using VmHostMonitor.Core.Vms;

namespace VmHostMonitor.Api.ErrorHandling;

internal sealed class DomainExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            VmNotFoundException => (StatusCodes.Status404NotFound, "VM not found"),
            InvalidVmStateException => (StatusCodes.Status409Conflict, "Invalid VM state"),
            VmOperationInProgressException => (StatusCodes.Status409Conflict, "Operation in progress"),
            PlatformNotSupportedException => (StatusCodes.Status503ServiceUnavailable, "Host metrics unavailable"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request"),
            _ => (0, string.Empty)
        };

        if (status == 0)
        {
            return false; // unknown error: let the default handler return a 500
        }

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = status,
                Title = title,
                Detail = exception.Message
            }
        });
    }
}