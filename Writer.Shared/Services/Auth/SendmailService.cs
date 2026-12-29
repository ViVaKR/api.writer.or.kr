using Microsoft.Extensions.Options;
using Writer.Core.Interfaces.Auth;
using Writer.Core.Options;
using MimeKit;
using MailKit;
using MailKit.Net.Smtp;
namespace Writer.Shared.Services.Auth;

public class SendmailService(
    IOptions<EmailConfig> options
) : ISendmailService
{
    private readonly EmailConfig _config = options.Value;

    public async Task<bool> SendmailAsync(string to, string subject, string body)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_config.FromName, _config.From));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        var bodyBuilder = new BodyBuilder { HtmlBody = body };
        message.Body = bodyBuilder.ToMessageBody();
        using var client = new SmtpClient();
        await client.ConnectAsync(_config.Host, _config.Port, MailKit.Security.SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(_config.From, _config.Password);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
        return true;
    }
}
