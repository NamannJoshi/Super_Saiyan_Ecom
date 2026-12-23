using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services;

public record TokenResult(string Token, DateTime ExpiresAt);

/// <param name="Token">The raw value; only ever sent to the client in a cookie, never stored.</param>
/// <param name="Hash">What gets persisted.</param>
public record RefreshTokenResult(string Token, string Hash, DateTime ExpiresAt);

/// <param name="Token">The raw value; only ever emailed, never stored.</param>
/// <param name="Hash">What gets persisted.</param>
public record ResetTokenResult(string Token, string Hash);

public interface IJwtTokenService
{
  /// <summary>Random single-use token for password-reset links. Hash it with <see cref="HashRefreshToken"/>.</summary>
  ResetTokenResult GenerateResetToken();
  TokenResult GenerateToken(User user);
  RefreshTokenResult GenerateRefreshToken();
  string HashRefreshToken(string rawToken);
}
