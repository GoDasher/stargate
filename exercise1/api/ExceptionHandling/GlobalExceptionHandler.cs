using Microsoft.AspNetCore.Diagnostics;
using StargateAPI.Controllers;

namespace StargateAPI.ExceptionHandling;

/// <summary>
/// Turns every exception that escapes a request into the same JSON <see cref="BaseResponse"/> the
/// endpoints return. A <see cref="BadHttpRequestException"/> is an expected error and keeps its
/// status code and message; anything else is a 500 with a generic message, so internal details
/// such as stack traces never reach the client.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        BaseResponse response;

        if (exception is BadHttpRequestException badRequest)
        {
            // An expected rejection of what the client sent, not a fault, so a warning without the
            // exception's stack trace.
            logger.LogWarning("Rejected {Method} {Path} with {StatusCode}: {Reason}",
                httpContext.Request.Method, httpContext.Request.Path, badRequest.StatusCode, badRequest.Message);

            response = Failure(badRequest.StatusCode, badRequest.Message);
        }
        else
        {
            // The exception handler middleware doesn't log exceptions that a handler reports as
            // handled, so unexpected ones are logged here.
            logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);

            response = Failure(StatusCodes.Status500InternalServerError, "An unexpected error occurred");
        }

        httpContext.Response.StatusCode = response.ResponseCode;
        await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);

        return true;
    }

    private static BaseResponse Failure(int statusCode, string message)
    {
        return new BaseResponse
        {
            Success = false,
            Message = message,
            ResponseCode = statusCode
        };
    }
}
