using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Writer.Core.EnumTypes;
using Writer.Core.Results;
using Writer.Shared.Constants;
using Writer.Shared.Exceptions;

namespace Writer.Shared.Middlewares;

public class GlobalResponseMiddleware(IWebHostEnvironment env, ILogger<GlobalResponseMiddleware> logger)
    : IMiddleware
{
    private readonly Lazy<byte[]> defaultAvatar = new(
        () =>
        {
            var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            return File.ReadAllBytes(Path.Combine(webRoot, "assets", "vivabm.png"));
        },
        LazyThreadSafetyMode.PublicationOnly);

    private static bool IsReadMethod(string method) => HttpMethods.IsGet(method)
        || HttpMethods.IsHead(method);

    private async Task<bool> TryWriteDefaultAvatarAsync(HttpContext context)
    {
        byte[] bytes;
        try
        {
            bytes = defaultAvatar.Value;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 기본 이미지가 없어도 500 대신 기존 404 표준 처리로 넘김
            logger.LogWarning(ex, "기본 아바타 파일을 읽을 수 없습니다.");
            return false;
        }

        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "image/png";
        context.Response.ContentLength = bytes.Length;
        // 나중에 실제 아바타를 업로드해도 기본 이미지가 캐시되어 남지 않도록
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.Headers["X-Default-Avatar"] = "1"; // 디버깅/클라이언트 구분용

        if (!HttpMethods.IsHead(context.Request.Method))
            await context.Response.Body.WriteAsync(bytes, context.RequestAborted);

        return true;
    }
    private static async Task HandleStandardErrorAsync(HttpContext context)
    {
        if (context.Response.HasStarted) return;

        var code = (RsCode)context.Response.StatusCode;
        var message = code switch
        {
            RsCode.BadRequest => "잘못된 요청입니다. 입력값을 확인해주세요.",
            RsCode.Unauthorized => "권한이 없거나 인증이 만료되었습니다.",
            RsCode.Forbidden => "접근할 권한이 없습니다.",
            RsCode.NotFound => "요청하신 정보를 찾을 수 없습니다.",
            _ => "예기치 않은 오류가 발생했습니다."
        };

        // Traceid 주입
        var traceId = context.TraceIdentifier;
        var result = Result<object>.Failure(code, message).WithTraceId(traceId);
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(result);
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var (code, message) = ExceptionMapper.Map(ex);

        var devDetail = env.IsDevelopment()
            ? $" [{ex.Message}]"
            : string.Empty;

        logger.LogError(ex, "[{TraceId}] 에러발생: {Message}", context.TraceIdentifier, message);

        if (context.Response.HasStarted)
        {
            // 이미 일부 전송됨: 깨진 응답을 끊어서 클라이언트가 알게 함
            context.Abort();
            return;
        }

        context.Response.ContentType = ContentTypes.Json;
        context.Response.StatusCode = (int)code;

        var result = Result<object>.Failure(code, message + devDetail)
            .WithTraceId(context.TraceIdentifier);

        await context.Response.WriteAsJsonAsync(result);
    }

    /// <summary>
    /// Invoke
    /// </summary>
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);

            if (context.Response.HasStarted) return;

            // 아마타 404 전용
            if (context.Response.StatusCode == StatusCodes.Status404NotFound &&
                IsReadMethod(context.Request.Method) &&
                context.Request.Path.StartsWithSegments(ApiRoutes.Files.Avatars) &&
                await TryWriteDefaultAvatarAsync(context)
                )
            {
                return;
            }

            var status = context.Response.StatusCode;
            var isStandardError = status is 400 or 401 or 403 or 404;
            var isJson = context.Response.ContentType?.Contains(ContentTypes.Json, StringComparison.OrdinalIgnoreCase) == true;

            if (isStandardError && !isJson) await HandleStandardErrorAsync(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // 클라이언트가 끊음: 에러 아님
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }
}
