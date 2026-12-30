namespace Writer.Core.Entities.Auth;

using Microsoft.AspNetCore.Identity;
using Writer.Core.Interfaces;

public class ApplicationUser : IdentityUser<Guid>, IAuditable, ISoftDeletable
{
    public string? FullName { get; set; }
    public required string Pseudonym { get; set; } = string.Empty;
    public string? Avatar { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiryTime { get; set; }
    public string? TrustedDeviceKey { get; set; }
    public DateTime? TrustedDeviceExpiry { get; set; }
    public string? Introduction { get; set; }
    public DateTime? TermsAgreedAt { get; set; }
    public DateTime? PrivacyAgreedAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public string? LastLoginIp { get; set; }
    public string? Provider { get; set; }
    public string TimeZone { get; set; } = "Asia/Seoul";
    public string Locale { get; set; } = "ko-KR";
    public uint RowVersion { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public bool IsDeleted => DeletedAt.HasValue;
    public virtual ICollection<ApplicationUserRole> UserRoles { get; set; } = [];
}
