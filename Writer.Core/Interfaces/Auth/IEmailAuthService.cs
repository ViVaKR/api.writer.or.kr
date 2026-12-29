using Writer.Core.Results;
using Writer.Core.Schemas;

namespace Writer.Core.Interfaces.Auth;

public interface IEmailAuthService
{
    Task<Result> VerifySendEmailAsync(EmailSchema.VerifyEmailRequest dto);

    Task<Result> ConfirmEmailAsync(EmailSchema.ConfirmEmailRequest dto);

    Task<Result<EmailSchema.IdentityResponse>> ForgotPasswordAsync(EmailSchema.ForgotPasswordRequest dto);

    Task<bool> SendTestEmailAsync(string email);
}
