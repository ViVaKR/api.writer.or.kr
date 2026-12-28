namespace Writer.Core.Common;

public record CacheResult<T>(T? Data, DateTime? ExpirationTime, bool IsCached);
