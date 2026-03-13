using System.Diagnostics;
using AtmApi.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace AtmApi.Application.Behaviors;

public class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var name = typeof(TRequest).Name;
        var sw = Stopwatch.StartNew();
        var response = await next(ct);
        sw.Stop();

        var status = response is IDomainResult result
            ? result.IsSuccess ? "Success" : $"Failure: {result.ErrorCode}"
            : "Completed";

        logger.LogInformation("{Command} handled in {ElapsedMs}ms - {Status}", name, sw.ElapsedMilliseconds, status);
        return response;
    }
}
