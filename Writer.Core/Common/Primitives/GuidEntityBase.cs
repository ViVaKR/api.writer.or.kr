using Writer.Core.Interfaces;

namespace Writer.Core.Common.Primitives;

public class GuidEntityBase : IAuditable, ISoftDeletable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
