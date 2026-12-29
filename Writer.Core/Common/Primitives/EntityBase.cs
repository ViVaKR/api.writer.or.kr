using Writer.Core.Interfaces;

namespace Writer.Core.Common.Primitives;

public class EntityBase : IAuditable, ISoftDeletable
{
    public long Id { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
