using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services;

public record TokenResult(string Token, DateTime ExpiresAt);

/// <param name="Token">The raw value; only ever sent to the client in a cookie, never stored.</param>
/// <param name="Hash">What gets persisted.</param>
public record RefreshTokenResult(string Token, string Hash, DateTime ExpiresAt);

public interface IJwtTokenService
{
  TokenResult GenerateToken(User user);
  RefreshTokenResult GenerateRefreshToken();
  string HashRefreshToken(string rawToken);
}
