namespace Writer.Shared.Constants;

public class AuditCategories
{
    public const string Auth = "Auth";
    public const string Account = "Account";
    public const string Email = "Email";
    public const string System = "System";
}

public class AuditActions
{
    public const string SignIn = "SignIn";
    public const string SignOut = "SignOut";
    public const string RefreshToken = "RefreshToken";

    // Account
    public const string SignUp = "SignUp";
    public const string UpdateUser = "UpdateUser";
    public const string DeleteUser = "DeleteUser";
    public const string ChangePassword = "ChangePassword";
    public const string ResetPassword = "ResetPassword";

    // Email
    public const string ConfirmEmail = "ConfirmEmail";
    public const string ForgotPassword = "ForgotPassword";
}
