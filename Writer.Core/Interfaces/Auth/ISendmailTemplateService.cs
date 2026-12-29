namespace Writer.Core.Interfaces.Auth;

public interface ISendmailTemplateService
{
    string GetWelcomeEmailHtml(string name, string pseudonym, string link);
    string SignUpMessage(string fullName, string pseudonym, string confirmationLink);
}
