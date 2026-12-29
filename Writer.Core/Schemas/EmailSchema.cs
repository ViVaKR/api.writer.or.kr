namespace Writer.Core.Schemas;

public class EmailSchema
{
    // ===== Requests =====
    public record ForgotPasswordRequest(string Email, string ReplyUrl);
    public record VerifyEmailRequest(string Email, string ReplyUrl);
    public record ConfirmEmailRequest(string Email, string Token);
    public record SendTestMailRequest(string ToMail);

    // ===== Responses =====
    public record IdentityResponse(string? Message, string? Pseudonym)
    {
        public static IdentityResponse Success(string message, string pseudonym)
            => new(message, pseudonym);
        public static IdentityResponse Fail(string message)
            => new(message, null);
    }
}
