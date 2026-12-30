using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Writer.Core.Interfaces.Log;
using Writer.Shared.Constants;
using Writer.Shared.Middlewares;

namespace Writer.Shared.Extensions;

public static class MiddlewareExtensions
{
    public static IApplicationBuilder UseWriterMiddlewares(this IApplicationBuilder app, IHostEnvironment env)
    {
        app.UseForwardedHeaders(); // 0 순위
        app.UseMiddleware<GlobalResponseMiddleware>(); // 1 순위
        app.UseExceptionHandler(); // 2 순위
        app.UseDefaultFiles();

        if (!env.IsDevelopment())
        {
            foreach (var item in StaticFolder.GetStaticWebFolders())
                app.MapCustomStaticFiles(item.Key, item.Value);
        }
        app.UseRouting();
        app.UseCors(AppInfrastructure.CorsPolicy);
        app.UseRateLimiter(); // 인증 트래픽 제한
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseAuditLog();

        return app;
    }

    /// <summary>
    /// 로그 서비스
    /// </summary>
    public class AuditLogMiddleware(RequestDelegate next)
    {
        private static readonly string[] ExcludePaths =
        [
            "/healthz",
            "/health",
            "/favicon.ico",
            "/swagger",
            "/metrics",
            "/AiChatHub",
            "/ChatHub",
            "/hubs"
        ];

        public async Task InvokeAsync(HttpContext context, ILogger<AuditLogMiddleware> logger)
        {
            var publicIp = context.GetClientIp();
            var path = context.Request.Path.Value ?? "";
            if (ExcludePaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            {
                await next(context);
                return;
            }

            await next(context);

            var userId = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                         ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);

            var userEmail = context.User.FindFirstValue(JwtRegisteredClaimNames.Email)
                            ?? context.User.FindFirstValue(ClaimTypes.Email);
            if (userId is null || userEmail is null) return;

            var statusCode = context.Response.StatusCode;
            var method = context.Request.Method;
            var requestPath = context.Request.Path;
            var userAgent = context.Request.Headers.UserAgent.ToString();

            // ✅ 새 스코프로 안전하게 Fire-and-forget
            var scopeFactory = context.RequestServices
                .GetRequiredService<IServiceScopeFactory>();

            _ = Task.Run(async () =>
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var auditLogService = scope.ServiceProvider
                        .GetRequiredService<IAuditLogService>();

                    var isSuccess = statusCode < 400;
                    var actionType = GetActionType(method, requestPath);
                    var category = GetCategory(requestPath);
                    // TODO: 필요한 경우 DB나 메모리에서 OldValue/NewValue를 가져오는 로직 추가
                    string? oldValueJson = null;
                    string? newValueJson = null;

                    // 로그 메시지 생성 (Vector 임베딩의 재료)
                    var logMessage = isSuccess ? $"{actionType} 성공" : $"실패: {statusCode}";

                    await auditLogService.LogAsync(
                        Guid.Parse(userId),
                        userEmail,
                        actionType,
                        category,
                        logMessage,
                        ipAddress: publicIp,
                        userAgent: userAgent,
                        requestPath: requestPath, // 위험군
                        httpMethod: method, // 위험군
                        oldValue: oldValueJson, // JSON 데이터 추가!
                        newValue: newValueJson,
                        isSuccess: isSuccess
                    );
                    logger.LogInformation("[AuditLog] 저장 완료 → {ActionType} / {Category}", actionType, category);
                }
                catch (Exception ex) // 👈 핵심! 예외 내용 보기
                {
                    logger.LogError(ex, "[AuditLog] ❌ 저장 실패 → {ErrorType}: {ErrorMessage}", ex.GetType().Name, ex.Message);
                }
            });
        }

        // 경로에서 ActionType 추출
        private static string GetActionType(string method, PathString path)
        {
            var p = path.Value?.ToLower() ?? "";
            return (method, p) switch
            {
                ("POST", var x) when x.Contains("signin") => AuditActions.SignIn,
                ("POST", var x) when x.Contains("signout") => AuditActions.SignOut,
                ("POST", var x) when x.Contains("signup") => AuditActions.SignUp,
                ("PUT", var x) when x.Contains("changepassword") => AuditActions.ChangePassword,
                ("DELETE", _) => AuditActions.DeleteUser,
                ("PUT", _) => AuditActions.UpdateUser,
                _ => $"{method}:{path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Root"}"
            };
        }

        private static string GetCategory(PathString path)
        {

            var p = path.Value?.ToLower() ?? "";
            if (p.Contains("auth")) return AuditCategories.Auth;
            if (p.Contains("account")) return AuditCategories.Account;
            return p.Contains("email") ? AuditCategories.Email : AuditCategories.System;
        }

        private static string Truncate(string value, int max)
            => value.Length <= max ? value : value[..max];

    }

    public static IApplicationBuilder UseAuditLog(this IApplicationBuilder app) => app.UseMiddleware<AuditLogMiddleware>();

    /// <summary>
    /// 클라이언트 IP. RemoteIpAddress 만 신뢰한다.
    /// X-Forwarded-For / X-Real-IP 헤더를 직접 읽으면 누구나 값을 위조할 수 있다.
    /// 프록시 뒤에서는 UseForwardedHeaders(신뢰 프록시 지정)가 RemoteIpAddress 를
    /// 실제 클라이언트 IP 로 바꿔 주므로, 애플리케이션 코드는 이 값만 쓰면 된다.
    /// </summary>
    public static string? GetClientIp(this HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress;
        if (ip is null) return null;
        return ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4().ToString() : ip.ToString();
    }
}
