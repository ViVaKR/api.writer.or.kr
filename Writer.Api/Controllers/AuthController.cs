using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Writer.Core.Interfaces.Auth;
using Writer.Core.Results;
using Writer.Core.Schemas;
using Writer.Shared.Constants;

namespace Writer.Api.Controllers;

/// <summary>
/// 가입, 로그인, 토큰 갱신.
/// 액세스 토큰은 본문으로, 리프레시 토큰은 HttpOnly 쿠키로만 내려 준다.
/// </summary>
[ApiController]
[Route("[controller]")]
[EnableRateLimiting(AppInfrastructure.AuthRateLimit)]
[RequestSizeLimit(16 * 1024)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthController(IAuthService authService, IEmailAuthService emailAuthService) : ControllerBase
{
    private const string RefreshCookie = "writer_rt";

    [HttpPost("SignUp")]
    [AllowAnonymous]
    [EnableRateLimiting(AppInfrastructure.EmailRateLimit)]
    public async Task<IActionResult> SignUp(AuthSchema.SignUp request)
        => Respond(await authService.SignUpAsync(request));

    [HttpPost("SignIn")]
    [AllowAnonymous]
    public async Task<IActionResult> SignIn(AuthSchema.SignIn request)
    {
        // IP 는 본문 값을 믿지 않고 연결 정보로 덮어쓴다.
        var trusted = request with { IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() };
        return RespondWithTokens(await authService.SignInAsync(trusted));
    }

    [HttpPost("Refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh()
    {
        var token = Request.Cookies[RefreshCookie] ?? string.Empty;
        return RespondWithTokens(await authService.RefreshTokenAsync(new AuthSchema.TokenRefresh(token)));
    }

    [HttpPost("SignOut")]
    [Authorize]
    public new async Task<IActionResult> SignOut()
    {
        var result = await authService.SignOutAsync(CurrentUserId);
        Response.Cookies.Delete(RefreshCookie, CookieOptionsFor(null));
        return Respond(result);
    }

    [HttpGet("Me")]
    [Authorize]
    public async Task<IActionResult> Me()
        => Respond(await authService.GetUserDetailAsync(CurrentUserId));

    [HttpPost("CheckPseudonym")]
    [AllowAnonymous]
    public async Task<ActionResult<bool>> CheckPseudonym(AuthSchema.CheckPseudonym request)
        => await authService.CheckPseudonymAsync(request);

    [HttpPost("ConfirmEmail")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(EmailSchema.ConfirmEmailRequest request)
        => Respond(await emailAuthService.ConfirmEmailAsync(request));

    [HttpPost("VerifyEmail")]
    [AllowAnonymous]
    [EnableRateLimiting(AppInfrastructure.EmailRateLimit)]
    public async Task<IActionResult> VerifyEmail(EmailSchema.VerifyEmailRequest request)
        => Respond(await emailAuthService.VerifySendEmailAsync(request));

    [HttpPost("ForgotPassword")]
    [AllowAnonymous]
    [EnableRateLimiting(AppInfrastructure.EmailRateLimit)]
    public async Task<IActionResult> ForgotPassword(EmailSchema.ForgotPasswordRequest request)
        => Respond(await emailAuthService.ForgotPasswordAsync(request));

    [HttpPost("ResetPassword")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(AuthSchema.ResetPassword request)
        => Respond(await authService.ResetPasswordAsync(request));

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private ObjectResult Respond(Result result) => StatusCode((int)result.Code, result);

    private ObjectResult RespondWithTokens(Result<AuthSchema.Identity> result)
    {
        if (result.Content is not { } identity) return Respond(result);

        if (identity.RefreshToken is { } refreshToken && identity.RefreshTokenExpiry is { } expiry)
            Response.Cookies.Append(RefreshCookie, refreshToken, CookieOptionsFor(new DateTimeOffset(expiry)));

        // 리프레시 토큰은 스크립트가 읽을 수 없게 본문에서 뺀다.
        return Respond(result with { Content = identity with { RefreshToken = null } });
    }

    // writer.or.kr 과 api.writer.or.kr 은 same-site 라 Strict 로도 전달된다.
    private static CookieOptions CookieOptionsFor(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/Auth",
        Expires = expires
    };
}
