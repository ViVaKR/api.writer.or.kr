using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;
using Writer.Core.Entities.Auth;
using Writer.Core.Interfaces.Auth;
using Writer.Core.Interfaces.Baduk;
using Writer.Core.Interfaces.Cache;
using Writer.Core.Interfaces.Log;
using Writer.Core.Interfaces.Ollama;
using Writer.Core.Interfaces.Public;
using Writer.Core.Options;
using Writer.Core.Results;
using Writer.Shared.Caching;
using Writer.Shared.Constants;
using Writer.Shared.Conventions;
using Writer.Shared.Data;
using Writer.Shared.Exceptions;
using Writer.Shared.Middlewares;
using Writer.Shared.Services.Auth;
using Writer.Shared.Services.Baduk;
using Writer.Shared.Services.Cache;
using Writer.Shared.Services.Log;
using Writer.Shared.Services.Ollama;
using Writer.Shared.Services.Public;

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
            .Validate(x => x.Sites.TryGetValue(AccountLinks.SiteKey, out var urls) && urls.Length > 0,
                "WebConfig:Sites:Writer 가 필요합니다. (메일 링크 주소)")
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

        // Form Options
        services.Configure<FormOptions>(options =>
        {
            options.MultipartBodyLengthLimit = UploadSize.Video; // 1GB //  1_073_741_824;
            // form-data 의 테스트 필드 최대 길이
            // filename, description, JSON metadata
            // 텍스트 필드는 보통 몇 KB 수준
            // 너무 크면 suface 공격 증가
            options.ValueLengthLimit = 1024 * 1024;

            // 각 파트의 헤더 길이 제한
            // 기본값 보다 살짝 여유
            // 긴 filename, metadata 대응
            // Content-Disposition: form-data; name="file"; filename="aaaa..."
            options.MultipartHeadersLengthLimit = 32 * 1024;

            // (핵심) 초과하면 디스크로 스풀링 (임시 파일)
            // 대용량 업로드 성능/안정성에 직결
            // 여러 명 동시에 업로드 가능성 있음
            // 2MG ~4MB 가 안정적
            options.MemoryBufferThreshold = 2 * 1024 * 1024;
        });

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor |
                ForwardedHeaders.XForwardedProto;

            options.ForwardLimit = 1;

            // Nginx 프록시 네트워크
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("192.168.0.0/24"));
        });

        // 처리율 제한 (Rate Limiting)
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(AppInfrastructure.EmailRateLimit, httpContext => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(1),
                    PermitLimit = 3,
                    QueueLimit = 0
                }
            ));

            // 로그인 / 2단계 인증 / 복구 코드 로그인: IP 당 1분에 10회
            // ※ Connection.RemoteIpAddress 는 UseForwardedHeaders() 가 먼저 실행되어야 실제 클라이언트 IP 가 된다.
            options.AddPolicy(AppInfrastructure.AuthRateLimit, httpContext => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(1),
                    PermitLimit = 10,
                    QueueLimit = 0
                }));

            options.AddPolicy(AppInfrastructure.BadukMoveRateLimit, httpContext => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(1),
                    PermitLimit = 60,
                    QueueLimit = 0
                }
            ));
            options.AddPolicy(AppInfrastructure.BadukRateLimit, httpContext => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(1),
                    PermitLimit = 12,
                    QueueLimit = 0
                }
            ));
            // 제한에 걸렸을 때의 응답.
            // 기본값은 본문이 없는 429 라서 프론트에 "Default 오류 (429)" 로만 보인다.
            // 기존 Result 응답과 같은 필드명(camelCase)으로 내려서 화면이 message 를 그대로 보여줄 수 있게 한다.
            options.OnRejected = async (context, ct) =>
            {
                var response = context.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;

                // 언제 다시 시도할 수 있는지 (초). 클라이언트/프록시가 참고할 수 있다.
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

                await response.WriteAsJsonAsync(new
                {
                    content = (object?)null,
                    isSuccess = false,
                    message = "요청이 너무 많습니다. 잠시 후 다시 시도해 주세요.",
                    code = StatusCodes.Status429TooManyRequests
                }, ct);
            };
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
    /// 5. Identity
    /// </summary>
    public static IServiceCollection AddIdentityConfiguration(this IServiceCollection services)
    {
        services.AddIdentity<ApplicationUser, ApplicationRole>(x =>
        {
            x.Password.RequireDigit = true;
            x.Password.RequiredLength = 10;
            x.Password.RequireNonAlphanumeric = false;
            x.Password.RequireUppercase = false;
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

    /// <summary>
    /// 6. Jwt Authentication
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. 등록된 설정 섹션을 바인딩하거나 직접 읽어서 가져오기
        var jwtConfig = configuration.GetSection(JwtConfig.SectionName).Get<JwtConfig>()
            ?? throw new InvalidOperationException("JwtConfig 설정이 존재하지 않습니다.");

        // 2. 🔑 보안 키 복호화 (정확하게 옵션 클래스의 Key 명칭을 저격!)
        var key = Encoding.UTF8.GetBytes(jwtConfig.Key ??
            throw new InvalidOperationException("JwtConfig:Key 가 없습니다."));

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(x =>
        {
            x.SaveToken = true;
            x.RequireHttpsMetadata = false;
            x.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtConfig.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtConfig.Audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.Zero,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha512],
                NameClaimType = JwtRegisteredClaimNames.Sub,
            };
            x.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var path = context.HttpContext.Request.Path;
                    if (path.StartsWithSegments("/hubs")
                        || path.StartsWithSegments("/ChatHub")
                        || path.StartsWithSegments("/AiChatHub"))
                    {
                        var accessToken = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(accessToken))
                            context.Token = accessToken;
                    }
                    return Task.CompletedTask;
                },
                OnAuthenticationFailed = context =>
                {
                    if (context.Exception is SecurityTokenException)
                    {
                        context.Response.Headers.Append("Token-Expired", "true");
                    }
                    return Task.CompletedTask;
                }
            };
        });

        return services;
    }

    /// <summary>
    /// 7. Vector
    /// </summary>
    public static IServiceCollection AddAiServices(this IServiceCollection services, IConfiguration configuration)
    {
        var ollama = configuration.GetSection(Ollama.SectionName).Get<Ollama>();

        var ollamaUrl = ollama?.BaseUrl
            ?? throw new InvalidOperationException("Ollama:BaseUrl 설정이 빠졌습니다.");

        services.AddHttpClient<IOllamaService, OllamaService>(client =>
        {
            client.BaseAddress = new Uri(ollamaUrl);
            client.Timeout = TimeSpan.FromMinutes(5);
        });
        return services;
    }

    /// <summary>
    /// 바둑 KataGo 중계 (M1 baduk-bridge)
    /// </summary>
    public static IServiceCollection AddBadukServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BadukConfig>()
            .Bind(configuration.GetSection(BadukConfig.SectionName))
            .Validate(x => Uri.TryCreate(x.BaseUrl, UriKind.Absolute, out _), "Baduk:BaseUrl 은 절대 주소여야 합니다.")
            .Validate(x => x.TimeoutSeconds is > 0 and <= 300, "Baduk:TimeoutSeconds 는 1 ~ 300 이어야 합니다.")
            .ValidateOnStart();

        services.AddHttpClient<IBadukService, BadukService>((provider, client) =>
        {
            var config = provider.GetRequiredService<IOptions<BadukConfig>>().Value;
            client.BaseAddress = new Uri(config.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(config.TimeoutSeconds);
        });
        return services;
    }

    /// <summary>
    /// 8. Middleware
    /// </summary>
    public static IServiceCollection AddWriterMiddlewares(this IServiceCollection services)
    {
        services.AddSingleton<GlobalResponseMiddleware>(); // 상태 : 아바타 캐시
        return services;
    }

    /// <summary>
    /// 9. Business Logic
    /// </summary>
    public static IServiceCollection AddBusinessService(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<AuthService>();

        // ================== [인증 및 코어 연합군] ==================
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IUserRoleService, UserRoleService>();
        services.AddScoped<ITwoFactorService, TwoFactorService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IFileValidationService, FileValidationService>();
        services.AddScoped<IFileManagerService, FileManagerService>();

        // ================== [미디어/동영상 중화기 중대] ==================
        services.AddScoped<IImageProcessorService, ImageProcessorService>();
        services.AddScoped<IVideoProcessorService, VideoProcessorService>();
        services.AddScoped<IFfmpegRunner, FfmpegRunner>();
        services.AddSingleton<IVideoJobQueue, VideoJobQueue>();
        services.AddHostedService<VideoProcessingWorker>();

        // ================== [이메일] ==================
        services.AddScoped<IEmailAuthService, EmailAuthService>();
        services.AddScoped<ISendmailService, SendmailService>();
        services.AddScoped<ISendmailTemplateService, SendmailTemplateService>();


        // ================== [일반 비즈니스로직] ==================
        // ================== [댓글 서비스] =====================
        // ================== [개별댓글 서비스] ==================
        return services;
    }
    /// <summary>
    /// 10. Database
    /// </summary>
    public static IServiceCollection AddDatabases(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(AppInfrastructure.DefaultConnection)
            ?? throw new Exception("DefaultConnection string is missing!");

        // 1. [Auth] 스키마
        RegisterVivabmDbContext<AuthDbContext>(SchemaTypes.Auth);

        // 2. [Public] 스키마
        RegisterVivabmDbContext<PublicDbContext>(SchemaTypes.Public);

        // 3. [Log] 스키마
        RegisterVivabmDbContext<LogDbContext>(SchemaTypes.Log);

        // 4. [Achive] 스키마

        // 5. [Comment] 스키마

        return services;

        void RegisterVivabmDbContext<TContext>(string schema) where TContext : DbContext
        {
            services.AddDbContext<TContext>(x =>
            {
                x.UseNpgsql(connectionString, npg =>
                {
                    npg.MigrationsAssembly(AppInfrastructure.MigrationsAssembly);
                    npg.UseNetTopologySuite();
                    npg.UseVector();

                    npg.MigrationsHistoryTable(AppInfrastructure.MigrationHistoryTable, schema);
                }).UseSnakeCaseNamingConvention();
            });
        }

    }


    /// <summary>
    /// 11. Redis
    /// Redis 연결 1개를 모두가 공유한다.
    ///  - IConnectionMultiplexer : 컨테이너가 수명 관리(종료 시 Dispose)
    ///  - IDistributedCache      : 같은 연결을 재사용 (별도 연결 생성 방지)
    ///  - HybridCache            : L1(파드 메모리) + L2(Redis), 스탬피드 방지, 태그 무효화
    ///  - IRedisCacheService     : 기존 소비자(Auth/Scripture 등)를 위해 유지
    /// </summary>
    public static IServiceCollection AddRedisCaching(this IServiceCollection services, IConfiguration configuration)
    {
        var redisConn = configuration.GetConnectionString(AppInfrastructure.RedisConnection)
                        ?? throw new InvalidOperationException("Redis connection string is missing!");

        // 인스턴스 등록(AddSingleton(instance))은 컨테이너가 Dispose 하지 않는다 → 팩토리로 등록.
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConn));

        // 키 접두사: 같은 Redis 를 다른 용도와 나눠 쓸 때 충돌 방지
        services.AddStackExchangeRedisCache(options => options.InstanceName = "Vivabm:");

        // 위에서 만든 멀티플렉서를 IDistributedCache 가 재사용하도록 연결 (.NET 8+)
        services.AddOptions<RedisCacheOptions>()
            .Configure<IConnectionMultiplexer>((options, mux) =>
                options.ConnectionMultiplexerFactory = () => Task.FromResult(mux));

        // HybridCache 는 등록된 IDistributedCache(Redis)를 자동으로 L2 로 사용한다.
        services.AddHybridCache(options =>
        {
            // 기본 1MB 를 넘는 항목은 캐시되지 않는다. 목록 응답(본문 포함)을 고려해 상향.
            options.MaximumPayloadBytes = 4 * 1024 * 1024;
            options.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(5),
                LocalCacheExpiration = TimeSpan.FromSeconds(30)
            };
        });
        // 엔티티 단위 캐시 표준화(접두사/태그/TTL). HybridCache 위에서 동작한다.
        services.AddSingleton<IEntityCacheFactory, EntityCacheFactory>();
        services.AddSingleton<IRedisCacheService, RedisCacheService>();
        return services;

    }
}
