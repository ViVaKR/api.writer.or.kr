using Writer.Core.Options;

namespace Writer.Core.Interfaces.Cache;

public interface IEntityCacheFactory
{
    IEntityCache Create(EntityCacheOptions options);
}
