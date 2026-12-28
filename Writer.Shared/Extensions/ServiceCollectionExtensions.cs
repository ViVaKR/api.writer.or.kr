using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Writer.Shared.Constants;

namespace Writer.Shared.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// 3개 프로젝트가 분산 환경(쿠버네티스)에서 인증 키를 공유하도록 다스리는 체 게바라 연합군 설정
    /// </summary>
    public static IServiceCollection AddCommonDataProtection(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        // 🛠️ 개발 환경이 아닐 때만 Redis 연합군 투입!
        if (environment.IsDevelopment()) return services;

        var redisConn = configuration.GetConnectionString(AppInfrastructure.RedisConnection)
                        ?? throw new InvalidOperationException("Redis connection string is missing for DataProtection!");

        // 🔥 핵심: 3개 프로젝트가 같은 암호화 키를 공유해야 하므로,
        // 공통 명칭(예: "Buddham.Shared.App")으로 애플리케이션 이름을 통일해 주는 게 가장 안전
        services.AddDataProtectionsWithRedis(AppInfrastructure.ProtectionName, redisConn);
        return services;
    }
}
