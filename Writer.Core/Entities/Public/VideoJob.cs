using Writer.Core.Options;

namespace Writer.Core.Entities.Public;

public record class VideoJob
{
    public string JobId { get; init; } = string.Empty;
    public string FileName { get; init; } = string.Empty;
    public string RawPath { get; init; } = string.Empty;
    public string BasePath { get; init; } = string.Empty;
    public VideoProcessOptions Options { get; init; } = new();
}
