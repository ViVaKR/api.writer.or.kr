using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Writer.Core.Entities.Auth;
using Writer.Core.Options;
using Writer.Core.Results;
using Writer.Shared.Constants;
using Writer.Shared.Conventions;
using Writer.Shared.Data;
using Writer.Shared.Exceptions;

namespace Writer.Shared.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// 1. 데이터 보호
    /// </summary>
    public static IServiceCollection AddCommonDataProtection(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment,
        ILoggingBuilder logging)
    {
        // 🛠️ 개발 환경이 아닐 때만 Redis 연합군 투입!
        if (environment.IsDevelopment()) return services;

        var redisConn = configuration.GetConnectionString(AppInfrastructure.RedisConnection)
                        ?? throw new InvalidOperationException("Redis connection string is missing for DataProtection!");

        // 🔥 핵심: 3개 프로젝트가 같은 암호화 키를 공유해야 하므로,
        // 공통 명칭(예: "Buddham.Shared.App")으로 애플리케이션 이름을 통일해 주는 게 가장 안전
        services.AddDataProtectionsWithRedis(AppInfrastructure.ProtectionName, redisConn);
        logging.AddFilter("Microsoft.AspNetCore.DataProtection.KeyManagement.XmlKeyManager", LogLevel.Error);
        return services;
    }

    /// <summary>
    /// 2. 옵션
    /// </summary>
    public static IServiceCollection AddApplicationOptions(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddOptions<JwtConfig>()
            .Bind(configuration.GetSection(JwtConfig.SectionName))
            .Validate(x => Encoding.UTF8.GetByteCount(x.Key) >= 64,
                "JwtConfig: Key는 UTF-8 기준 64바이트 이상이어여 합니다. (HS512)")
            .Validate(x => !string.IsNullOrWhiteSpace(x.Issuer) && !string.IsNullOrWhiteSpace(x.Audience),
                "JwtConfig:Issur, Audience 가 필요합니다.")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<EmailConfig>()
            .Bind(configuration.GetSection(EmailConfig.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<WebConfig>()
            .Bind(configuration.GetSection(WebConfig.SectionName))
            .Validate(x => x.Sites.Count > 0, "WebConfig:Sites 가 비어 있습니다.")
            .Validate(x => x.AllUrls.All(u =>
                Uri.TryCreate(u, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && !u.EndsWith('/')),
                    "WebConfig:Sites 의 모든 URL은 끝 슬래시 없는 절대 https 주서여야 합니다.")
            .ValidateOnStart();

        services.AddOptions<StorageConfig>()
            .Bind(configuration.GetSection(StorageConfig.SectionName))
            .ValidateOnStart();

        services.AddOptions<Ollama>()
            .Bind(configuration.GetSection(Ollama.SectionName))
            .ValidateOnStart();

        /// <summary>
        /// 파일 업로드(Form) 용량 및 제한 설정
        /// </summary>
        services.AddOptions<FormOptions>()
            .Configure(options =>
            {
                options.MultipartBodyLengthLimit = UploadSize.Video;
                options.ValueLengthLimit = UploadSize.MB;
                options.MultipartHeadersLengthLimit = 32 * UploadSize.KB;
                options.MemoryBufferThreshold = 2 * UploadSize.MB;
            });

        /// <summary>
        /// 프락시 환경에서의 Forwarded Headers 설정
        /// </summary>
        services.AddOptions<ForwardedHeadersOptions>()
            .Configure(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.ForwardLimit = 1;
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("192.168.0.0/24"));
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("192.168.219.0/24"));
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("10.244.0.0/16"));
            });

        return services;
    }

    /// <summary>
    /// 3. 인프라
    /// </summary>
    public static IServiceCollection AddInfrastructureConfigs(this IServiceCollection services)
    {
        services.AddExceptionHandler<GlobalExceptionHandler>(); // 전역 예외 처리
        services.AddProblemDetails(); // 표준 오류 응답 지원
        services.AddHealthChecks(); // 상태 확인
        services.AddHttpClient(); // 외부 HTTP 통신 가반
        services.AddHttpContextAccessor(); // 현재 HTTP 요청 정보 접근
        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IHostEnvironment>((cors, env) =>
            {
                var localRegex = Origins.LocalhostOriginsRegex();

                cors.AddPolicy(AppInfrastructure.CorsPolicy, p => p
                    .SetIsOriginAllowed(origin =>
                    {
                        if (string.IsNullOrWhiteSpace(origin))
                            return false;

                        return Origins.AllowedOriginsRegex.IsMatch(origin)
                            || (env.IsDevelopment() && localRegex.IsMatch(origin));
                    })
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()
                    .SetPreflightMaxAge(TimeSpan.FromHours(2)));
            });

        // 처리율 제한 (Rate Limiting)
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("email", httpContext => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(1),
                    PermitLimit = 3,
                    QueueLimit = 0
                }
            ));
        });
        return services;
    }

    /// <summary>
    /// 4. 컨트롤러
    /// </summary>
    public static IServiceCollection AddControllerServices(this IServiceCollection services)
    {
        services.AddControllers(x =>
        {
            // 🌟 [정석] 임시로 컨테이너를 구워 로거를 공수하되, 스코프를 타서 누수 차단!
            using var provider = services.BuildServiceProvider();
            var logger = provider.GetRequiredService<ILogger<EnforceHttpMethodConvention>>();

            // 실수 방지 전수조사 개시
            x.Conventions.Add(new EnforceHttpMethodConvention(logger, throwOnMissingMethod: false));
        })
        .AddJsonOptions(options => AppJsonOptions.Configure(options.JsonSerializerOptions))
        .ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = ctx =>
            {
                var errors = ctx.ModelState
                    .Where(e => e.Value is { Errors.Count: > 0 })
                    .ToDictionary(
                        e => e.Key,
                        e => e.Value!.Errors.Select(x => x.ErrorMessage).ToArray());

                return new BadRequestObjectResult(
                    Result.ValidationFailed(errors).WithTraceId(ctx.HttpContext.TraceIdentifier));
            };
        });
        return services;
    }

    /// <summary>
    /// Identity
    /// </summary>
    public static IServiceCollection AddIdentityConfiguration(this IServiceCollection services)
    {
        services.AddIdentity<ApplicationUser, ApplicationRole>(x =>
        {
            x.Password.RequireDigit = true;
            x.Password.RequiredLength = 8;
            x.Password.RequireNonAlphanumeric = true;
            x.Password.RequireUppercase = true;
            x.Password.RequireLowercase = true;
            x.User.RequireUniqueEmail = true;
            x.Lockout.AllowedForNewUsers = true;
            x.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            x.Lockout.MaxFailedAccessAttempts = 5;
            x.SignIn.RequireConfirmedEmail = false;
        })
        .AddEntityFrameworkStores<AuthDbContext>()
        .AddDefaultTokenProviders()
        .AddRoles<ApplicationRole>()
        .AddSignInManager();
        // 이메일, 비밀번호 찾기 토큰 유효시간
        services.Configure<DataProtectionTokenProviderOptions>(opt => opt.TokenLifespan = TimeSpan.FromHours(1));
        return services;
    }
}
