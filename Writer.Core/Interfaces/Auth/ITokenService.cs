using System.Security.Claims;
using Writer.Core.Entities.Auth;

namespace Writer.Core.Interfaces.Auth;

public interface ITokenService
{
    Task<string> GenerateAccessTokenAsync(ApplicationUser user);
    string GenerateRefreshToken();
    string HashRefreshToken(string refreshToken);
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
}
