using SuperSaiyanEcom.Application.Models;

namespace SuperSaiyanEcom.Application.Services;

public interface IAuthService
{
  /// <exception cref="Exceptions.ConflictException">The email is already registered.</exception>
  Task<AuthResult> Register(RegisterRequest request, CancellationToken cancellationToken = default);

  /// <returns>null when the credentials are invalid.</returns>
  Task<AuthResult?> Login(LoginRequest request, CancellationToken cancellationToken = default);

  /// <summary>Rotates the refresh token and issues a new access token.</summary>
  /// <returns>null when the token is unknown, expired, revoked or reused.</returns>
  Task<AuthResult?> Refresh(string rawRefreshToken, CancellationToken cancellationToken = default);

  /// <summary>Revokes the whole token family. Unknown tokens are ignored.</summary>
  Task Logout(string rawRefreshToken, CancellationToken cancellationToken = default);

  /// <summary>
  /// Emails a reset link if the email belongs to an account. Returns normally either way, so callers
  /// cannot tell which emails are registered.
  /// </summary>
  Task ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken = default);

  /// <summary>Sets the new password and revokes every session of the user.</summary>
  /// <returns>false when the token is unknown, expired, used, or belongs to another user.</returns>
  Task<bool> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken = default);
}
