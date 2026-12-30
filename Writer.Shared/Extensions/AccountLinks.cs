using Writer.Core.Options;

namespace Writer.Shared.Extensions;

/// <summary>
/// 메일에 넣는 링크. 주소는 서버 설정(WebConfig:Sites:Writer)에서만 가져온다.
/// 클라이언트가 보낸 주소를 쓰면 토큰이 남의 사이트로 넘어갈 수 있다.
/// </summary>
public static class AccountLinks
{
    public const string SiteKey = "Writer";

    extension(WebConfig config)
    {
        public string ConfirmEmailLink(string email, string encodedToken)
            => Build(config, "auth/confirm-email", email, encodedToken);

        public string ResetPasswordLink(string email, string encodedToken)
            => Build(config, "auth/reset-password", email, encodedToken);
    }

    private static string Build(WebConfig config, string path, string email, string encodedToken)
        => $"{config.Sites[SiteKey][0]}/{path}?email={Uri.EscapeDataString(email)}&token={encodedToken}";
}
