using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Writer.Core.Interfaces.Baduk;
using Writer.Core.Schemas;
using Writer.Shared.Constants;

namespace Writer.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class BadukController(IBadukService badukService) : ControllerBase
{
    // 프론트에 로그인 화면이 생기기 전까지 익명 허용, 대신 IP별 처리율 제한.
    [HttpPost("analyze")]
    [AllowAnonymous]
    [EnableRateLimiting(AppInfrastructure.BadukRateLimit)]
    [RequestSizeLimit(16 * 1024)]
    public async Task<ActionResult<BadukAnalysis>> Analyze(BadukAnalyzeRequest request, CancellationToken ct)
        => await badukService.AnalyzeAsync(request, ct);

    // AI 대국은 한 수마다 부르므로 제한을 따로 둔다.
    [HttpPost("move")]
    [AllowAnonymous]
    [EnableRateLimiting(AppInfrastructure.BadukMoveRateLimit)]
    [RequestSizeLimit(16 * 1024)]
    public async Task<ActionResult<BadukMove>> Move(BadukMoveRequest request, CancellationToken ct)
        => await badukService.MoveAsync(request, ct);
}
