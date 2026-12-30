namespace Writer.Core.Schemas;

public class EmailSchema
{
    // ===== Requests =====
    public record ForgotPasswordRequest(string Email);
    public record VerifyEmailRequest(string Email);
    public record ConfirmEmailRequest(string Email, string Token);
    public record SendTestMailRequest(string ToMail);
}
