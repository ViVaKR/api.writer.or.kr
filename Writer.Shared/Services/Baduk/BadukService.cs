using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Writer.Core.EnumTypes;
using Writer.Core.Interfaces.Baduk;
using Writer.Core.Options;
using Writer.Core.Schemas;
using Writer.Shared.Exceptions;

namespace Writer.Shared.Services.Baduk;

/// <summary>M1 baduk-bridge 의 /analyze, /move 를 대신 호출한다. 키는 여기서만 붙인다.</summary>
public class BadukService(
    HttpClient http,
    IOptions<BadukConfig> options,
    ILogger<BadukService> logger) : IBadukService
{
    private const int BoardPoints = 361;

    public async Task<BadukAnalysis> AnalyzeAsync(BadukAnalyzeRequest request, CancellationToken ct)
    {
        var analysis = await PostAsync<BadukAnalysis>(
            "analyze", new { moves = request.Moves, komi = request.Komi }, ct);
        return analysis.Ownership is { Length: BoardPoints } ? analysis : throw InvalidReply();
    }

    public async Task<BadukMove> MoveAsync(BadukMoveRequest request, CancellationToken ct)
    {
        var move = await PostAsync<BadukMove>(
            "move", new { moves = request.Moves, komi = request.Komi, level = request.Level }, ct);
        return string.IsNullOrEmpty(move.Move) ? throw InvalidReply() : move;
    }

    private async Task<T> PostAsync<T>(string path, object body, CancellationToken ct)
    {
        var apiKey = options.Value.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogError("Baduk:ApiKey 가 비어 있습니다.");
            throw new WriterException(RsCode.ServiceUnavailable, "바둑 AI 를 지금은 사용할 수 없습니다.");
        }

        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = JsonContent.Create(body)
            };
            message.Headers.Add("X-Api-Key", apiKey);

            using var response = await http.SendAsync(message, ct);
            if (!response.IsSuccessStatusCode) throw ToException(response.StatusCode);

            return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw InvalidReply();
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "바둑 중계 시간 초과");
            throw new WriterException(RsCode.GatewayTimeout, "바둑 AI 의 응답 시간이 초과되었습니다.");
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "바둑 중계에 연결할 수 없습니다.");
            throw new WriterException(RsCode.ServiceUnavailable, "바둑 AI 서버에 연결할 수 없습니다.");
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "바둑 중계 응답을 읽을 수 없습니다.");
            throw InvalidReply();
        }
    }

    private WriterException InvalidReply()
    {
        logger.LogError("바둑 중계 응답의 형식이 다릅니다.");
        return new WriterException(RsCode.BadGateway, "바둑 AI 의 응답이 올바르지 않습니다.");
    }

    private WriterException ToException(HttpStatusCode status)
    {
        logger.LogWarning("바둑 중계 응답 {Status}", (int)status);

        return status switch
        {
            HttpStatusCode.BadRequest => new(RsCode.BadRequest, "둘 수 없는 수가 있습니다."),
            HttpStatusCode.TooManyRequests => new(RsCode.TooManyRequests, "요청이 몰렸습니다. 잠시 후 다시 해 주세요."),
            HttpStatusCode.GatewayTimeout => new(RsCode.GatewayTimeout, "바둑 AI 의 응답 시간이 초과되었습니다."),
            // 중계의 401 은 서버 설정 문제다. 브라우저에 401 을 그대로 넘기지 않는다.
            _ => new(RsCode.BadGateway, "바둑 AI 서버가 요청을 처리하지 못했습니다.")
        };
    }
}
