using MediatR;
using System.Diagnostics;

namespace StargateAPI.Logging
{
    /// <summary>
    /// Logs every MediatR request that completes successfully. Pre-processors run before this
    /// behavior, so rejected requests never reach it; failures are logged by GlobalExceptionHandler.
    /// </summary>
    public class RequestLoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly ILogger<RequestLoggingBehavior<TRequest, TResponse>> _logger;

        public RequestLoggingBehavior(ILogger<RequestLoggingBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            if (request is INotLogged) return await next();

            var stopwatch = Stopwatch.StartNew();

            // If the handler throws, the exception passes straight through without a success log.
            var response = await next();

            // The @ tells Serilog to store the request's properties as structured data.
            _logger.LogInformation("{RequestName} succeeded in {ElapsedMilliseconds} ms: {@Request}",
                typeof(TRequest).Name, stopwatch.ElapsedMilliseconds, request);

            return response;
        }
    }
}
