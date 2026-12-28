using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Writer.Core.Interfaces.Cache;
using Writer.Core.Options;

namespace Writer.Shared.Caching;

public class EntityCacheFactory(HybridCache cache, ILoggerFactory loggerFactory)
    : IEntityCacheFactory
{
    private readonly ConcurrentDictionary<string, (EntityCacheOptions Options, IEntityCache Cache)> _byPrefix = new();
    private readonly ConcurrentDictionary<string, string> _prefixByTag = new();

    public IEntityCache Create(EntityCacheOptions options)
    {
        var entry = _byPrefix.GetOrAdd(options.Prefix, _ =>
            (options, new EntityCache(cache, loggerFactory.CreateLogger($"EntityCache.{options.EntityName}"), options)));

        if (entry.Options.EntityName != options.EntityName || entry.Options.Tag != options.Tag)
            throw new InvalidOperationException(
                $"캐시 Prefix '{options.Prefix}' 가 '{entry.Options.EntityName}' 와 '{options.EntityName}' 에서 중복 사용되고 있습니다. " +
                "엔티티마다 고유한 Prefix 를 써야 합니다 (EntityCacheOptionsFactory.For<TEntity> 권장).");

        var owner = _prefixByTag.GetOrAdd(options.Tag, options.Prefix);
        if (owner != options.Prefix)
            throw new InvalidOperationException(
                $"캐시 Tag '{options.Tag}' 가 Prefix '{owner}' 와 '{options.Prefix}' 에서 중복 사용되고 있습니다. " +
                "같은 Tag 는 서로의 캐시를 함께 무효화합니다.");

        return entry.Cache;
    }
}
