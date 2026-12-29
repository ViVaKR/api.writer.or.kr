using Writer.Core.Entities.Public;

namespace Writer.Core.Interfaces.Public;

public interface IVideoJobQueue
{
    ValueTask EnqueueAsync(VideoJob job, CancellationToken ct = default);
    ValueTask<VideoJob> DequeueAsync(CancellationToken ct);
}
