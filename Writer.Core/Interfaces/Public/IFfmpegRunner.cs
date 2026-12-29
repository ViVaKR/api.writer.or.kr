using Writer.Core.Common.Results;
using Writer.Core.Entities.Public;

namespace Writer.Core.Interfaces.Public;

public interface IFfmpegRunner
{
    Task<FfmpegResult> RunAllAsync(VideoJob job, CancellationToken ct = default);
}
