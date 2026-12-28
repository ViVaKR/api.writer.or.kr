using Microsoft.Extensions.Configuration;
using Writer.Core.Interfaces.Ollama;
using Writer.Core.Schemas;

namespace Writer.Shared.Services.Ollama;

public class OllamaService(HttpClient httpClient, IConfiguration configuration) : IOllamaService
{
    public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken ct)
    {
        var model = configuration["Ollama:Model"] ?? "bge-m3";
        var response = await httpClient.PostAsJsonAsync("api/embed", new { model, input = text }, ct);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<OllamaEmbedSchema>(cancellationToken: ct);

        return result?.Embedding[0] ?? throw new Exception("임베딩 생성 실패");
    }
}
