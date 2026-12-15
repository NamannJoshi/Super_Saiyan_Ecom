using SuperSaiyanEcom.Application.Models;

namespace SuperSaiyanEcom.Application.Services;

public interface IAuthService
{
  /// <exception cref="Exceptions.ConflictException">The email is already registered.</exception>
  Task<AuthResponse> Register(RegisterRequest request, CancellationToken cancellationToken = default);

  /// <returns>null when the credentials are invalid.</returns>
  Task<AuthResponse?> Login(LoginRequest request, CancellationToken cancellationToken = default);
}
