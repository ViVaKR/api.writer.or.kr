using Writer.Core.Schemas;

namespace Writer.Core.Interfaces.Baduk;

public interface IBadukService
{
    Task<BadukAnalysis> AnalyzeAsync(BadukAnalyzeRequest request, CancellationToken ct);

    Task<BadukMove> MoveAsync(BadukMoveRequest request, CancellationToken ct);
}
