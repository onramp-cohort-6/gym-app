using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;

namespace Core.Application.Common.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;

        _logger.LogDebug("Handling {RequestName}", requestName);

        var sw = Stopwatch.StartNew();
        var response = await next();
        sw.Stop();

        if (response.IsFailure)
        {
            _logger.LogWarning(
                "Request {RequestName} failed in {ElapsedMs}ms — ErrorType={ErrorType} Code={ErrorCode}",
                requestName,
                sw.ElapsedMilliseconds,
                response.Error.Type,
                response.Error.Code);

            return response;
        }

        _logger.LogInformation(
            "Request {RequestName} succeeded in {ElapsedMs}ms",
            requestName,
            sw.ElapsedMilliseconds);

        return response;
    }
}
