namespace Writer.Core.Interfaces.Auth;

public interface ISendmailService
{
    Task<bool> SendmailAsync(string to, string subject, string body);
}
