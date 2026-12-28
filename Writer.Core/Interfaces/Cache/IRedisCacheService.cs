using Writer.Core.Common;

namespace Writer.Core.Interfaces.Cache;

public interface IRedisCacheService
{
    Task<CacheResult<T>> GetOrSetCacheAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null);
    Task RemoveAsync(string key);
    Task RemoveByPrefixAsync(string prefix);
}
