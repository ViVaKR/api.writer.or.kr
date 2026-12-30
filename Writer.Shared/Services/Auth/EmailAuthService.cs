using System.Net;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Writer.Core.Entities.Auth;
using Writer.Core.EnumTypes;
using Writer.Core.Interfaces.Auth;
using Writer.Core.Options;
using Writer.Core.Results;
using Writer.Core.Schemas;
using Writer.Shared.Extensions;

namespace Writer.Shared.Services.Auth;

public class EmailAuthService(
    ISendmailService sendmailService,
    UserManager<ApplicationUser> userManager,
    IOptions<WebConfig> webConfig,
    ILogger<EmailAuthService> logger
) : IEmailAuthService
{
    public async Task<Result> ConfirmEmailAsync(EmailSchema.ConfirmEmailRequest dto)
    {
        var user = await userManager.FindByEmailAsync(dto.Email);

        if (user is null)
            return Result.Failure(RsCode.Forbidden, "인증 정보를 확인할 수 없습니다.");

        if (user.EmailConfirmed)
            return Result.Success("이미 인증이 완료된 사용자입니다. 로그인을 진행해 주세요.");

        try
        {
            var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(dto.Token));
            var result = await userManager.ConfirmEmailAsync(user, decodedToken);

            if (!result.Succeeded)
                return Result.Failure(RsCode.BadRequest, "인증 토큰이 유효하지 않거나 만료되었습니다.");

            return Result.Success("이메일 인증이 성공적으로 완료되었습니다.");
        }
        catch (FormatException)
        {
            return Result.Failure(RsCode.BadRequest, "인증 토큰이 유효하지 않거나 만료되었습니다.");
        }
    }

    /// <summary>
    /// 비밀번호 분실신고처. 가입 여부와 상관없이 같은 응답을 돌려준다.
    /// </summary>
    public async Task<Result> ForgotPasswordAsync(EmailSchema.ForgotPasswordRequest dto)
    {
        var user = await userManager.FindByEmailAsync(dto.Email);
        if (user is { IsActive: true } && await userManager.IsEmailConfirmedAsync(user))
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var resetLink = webConfig.Value.ResetPasswordLink(user.Email!, encodedToken);
            var message = BuildVerifyEmailHtml(resetLink, user.FullName ?? user.Pseudonym);
            await TrySendAsync(user.Email!, "비밀번호 재설정 안내", message);
        }

        return Result.Success("가입되어 있고 인증된 메일이라면 재설정 링크를 보냈습니다. 메일함을 확인해 주세요.");
    }

    // 발송 실패가 500 으로 나가면 가입된 메일인지 드러나므로 기록만 남긴다.
    private async Task TrySendAsync(string to, string subject, string body)
    {
        try
        {
            await sendmailService.SendmailAsync(to, subject, body);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "메일 발송 실패: {Subject}", subject);
        }
    }

    public async Task<bool> SendTestEmailAsync(string email)
    {
        bool result = await sendmailService.SendmailAsync(
            email,
            "테스트 이메일입니다.",
            "<h1>이것은 테스트 이메일입니다.</h1><p>이메일 서비스를 확인합니다.</p>");

        return result;
    }

    public async Task<Result> VerifySendEmailAsync(EmailSchema.VerifyEmailRequest dto)
    {
        var user = await userManager.FindByEmailAsync(dto.Email);

        const string sent = "인증이 필요한 메일이라면 인증 링크를 보냈습니다. 메일함을 확인해 주세요.";

        if (user is null || user.EmailConfirmed)
            return Result.Success(sent);

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var confirmationLink = webConfig.Value.ConfirmEmailLink(user.Email!, encodedToken);
        var mailBody = BuildConfirmationEmailHtml(confirmationLink);
        await TrySendAsync(user.Email!, "[writer.or.kr] 이메일 인증을 완료해주세요", mailBody);

        return Result.Success(sent);
    }

    /// <summary>
    /// 이메일 인증 요청 시 발송되는 메일의 HTML 템플릿을 생성하는 메서드입니다.
    /// </summary>
    private static string BuildConfirmationEmailHtml(string link) =>
        $"""
         <div style="font-family:sans-serif;max-width:560px;margin:0 auto;border-radius:12px;overflow:hidden;border:1px solid #e8e8e4;">

         <div style="background:#2C2C2A;padding:2rem;text-align:center;">
          <div style="font-size:24px;color:#FAC775;letter-spacing:0.15em;font-weight:500;">🪷 BUDDHAM</div>
          <div style="font-size:11px;color:#888780;margin-top:6px;letter-spacing:0.2em;">buddham.co.kr</div>
         </div>

         <div style="padding:2.5rem 2rem;text-align:center;background:#ffffff;">
          <div style="width:56px;height:56px;border-radius:50%;background:#FAEEDA;display:inline-flex;align-items:center;justify-content:center;margin-bottom:1.5rem;">
            <span style="font-size:24px;">✉️</span>
          </div>
          <p style="font-size:18px;font-weight:500;color:#2C2C2A;margin:0 0 1.5rem;">이메일 인증</p>

          <div style="border-left:3px solid #FAC775;padding-left:1rem;margin:1.5rem 0;text-align:left;">
            <p style="font-size:14px;color:#5F5E5A;margin:0;line-height:1.8;">
              부처님의 자비 아래,<br>아래 버튼을 클릭하여 인증을 완료하십시오.
            </p>
          </div>

          <div style="margin:2rem 0;">
            <a href="{link}" style="display:inline-block;background:#2C2C2A;color:#FAC775;text-decoration:none;padding:14px 40px;border-radius:8px;font-size:15px;font-weight:500;letter-spacing:0.05em;">
              이메일 확인하기
            </a>
          </div>

          <div style="background:#f9f9f7;border-radius:8px;padding:1rem 1.25rem;margin-bottom:1.5rem;text-align:left;">
            <p style="font-size:12px;color:#888780;margin:0 0 6px;">링크가 작동하지 않나요?</p>
            <a href="{link}" style="font-size:11px;color:#BA7517;word-break:break-all;text-decoration:none;">{link}</a>
          </div>

          <div style="border-top:1px solid #e8e8e4;padding-top:1.5rem;">
            <p style="font-size:12px;color:#B4B2A9;margin:0;line-height:1.8;text-align:center;">
              본 메일은 발신 전용입니다. 직접 요청하지 않으셨다면 무시하셔도 됩니다.<br>
              © 2026 Buddham · 불법(佛法)의 웹
            </p>
          </div>
         </div>

         </div>
         """;

    private static string BuildVerifyEmailHtml(string resetLink, string fullName) =>
        $"""
         <div style="background:#f5f5f0;padding:2rem;font-family:sans-serif;">
         <div style="max-width:560px;margin:0 auto;background:#ffffff;border-radius:12px;overflow:hidden;border:1px solid #e8e8e4;">

         <div style="background:#2C2C2A;padding:2rem;text-align:center;">
         <div style="font-size:24px;color:#FAC775;letter-spacing:0.15em;font-weight:500;">🪷 BUDDHAM</div>
         <div style="font-size:11px;color:#888780;margin-top:6px;letter-spacing:0.2em;">buddham.co.kr</div>
         </div>

         <div style="padding:2.5rem 2rem;">
         <p style="font-size:14px;color:#888780;margin:0 0 4px;">안녕하세요,</p>
         <p style="font-size:20px;font-weight:500;color:#2C2C2A;margin:0 0 1.5rem;">{WebUtility.HtmlEncode(fullName)} 님</p>

         <div style="border-left:3px solid #FAC775;padding-left:1rem;margin-bottom:2rem;">
         <p style="font-size:14px;color:#5F5E5A;margin:0;line-height:1.8;">
         비밀번호 재설정 요청이 접수되었습니다.<br>
         아래 버튼을 통해 새로운 비밀번호를 설정하실 수 있습니다.
         </p>
         </div>

         <div style="text-align:center;margin:2rem 0;">
         <a href="{resetLink}"
         style="display:inline-block;background:#2C2C2A;color:#FAC775;text-decoration:none;
         padding:14px 40px;border-radius:8px;font-size:15px;font-weight:500;letter-spacing:0.05em;">
         비밀번호 재설정
         </a>
         </div>

         <div style="background:#f9f9f7;border-radius:8px;padding:1rem 1.25rem;margin-bottom:2rem;">
         <p style="font-size:13px;color:#5F5E5A;margin:0;">
         ⏱ 이 링크는 발송 후 <strong style="color:#2C2C2A;">1시간</strong> 동안만 유효합니다.
         </p>
         </div>

         <div style="border-top:1px solid #e8e8e4;padding-top:1.5rem;text-align:center;">
         <p style="font-size:12px;color:#B4B2A9;margin:0;line-height:1.8;">
         본 메일은 발신 전용입니다. 직접 요청하지 않으셨다면 무시하셔도 됩니다.<br>
         © 2026 Buddham · 불법(佛法)의 웹
         </p>
         </div>
         </div>

         </div>
         </div>
         """;
}
