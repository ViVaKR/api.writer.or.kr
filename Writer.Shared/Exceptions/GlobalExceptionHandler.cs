using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Writer.Core.Results;
using Writer.Shared.Constants;

namespace Writer.Shared.Exceptions;

public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IWebHostEnvironment env
) : IExceptionHandler
{

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken ct)
    {
        if (httpContext.Response.HasStarted) return true;

        var (code, message) = ExceptionMapper.Map(exception);

        var devDetail = env.IsDevelopment() ? $" [{exception?.Message}]" : string.Empty;
        logger.LogError(exception, "[{TraceId}] 예외 발생: {Message}", httpContext.TraceIdentifier, message);

        httpContext.Response.StatusCode = (int)code;
        httpContext.Response.ContentType = ContentTypes.Json; // "application/json
        var result = Result<object>.Failure(code, message + devDetail)
            .WithTraceId(httpContext.TraceIdentifier);
        await httpContext.Response.WriteAsJsonAsync(result, ct);
        return true;
    }
}
