using Writer.Core.Schemas;

namespace Writer.Core.Interfaces.Baduk;

public interface IBadukService
{
    Task<BadukAnalysis> AnalyzeAsync(BadukAnalyzeRequest request, CancellationToken ct);
}
