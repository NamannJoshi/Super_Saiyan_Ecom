using AutoMapper;
using SuperSaiyanEcom.Application.Exceptions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class AuthService : IAuthService
{
  private const int WorkFactor = 12;

  // Verified against when the email is unknown, so login time doesn't reveal which emails exist.
  private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("not-a-real-password", WorkFactor);

  private readonly IUserRepository users;
  private readonly IJwtTokenService tokens;
  private readonly IMapper mapper;

  public AuthService(IUserRepository users, IJwtTokenService tokens, IMapper mapper)
  {
    this.users = users;
    this.tokens = tokens;
    this.mapper = mapper;
  }

  public async Task<AuthResponse> Register(RegisterRequest request, CancellationToken cancellationToken = default)
  {
    var email = NormalizeEmail(request.Email);

    if (await this.users.EmailExists(email, cancellationToken))
      throw new ConflictException("Email is already registered.");

    var hash = BCrypt.Net.BCrypt.HashPassword(request.Password, WorkFactor);
    var user = new User(request.Username.Trim(), email, hash);
    await this.users.Create(user, cancellationToken);

    return this.BuildResponse(user);
  }

  public async Task<AuthResponse?> Login(LoginRequest request, CancellationToken cancellationToken = default)
  {
    var user = await this.users.GetByEmail(NormalizeEmail(request.Email), cancellationToken);

    if (user is null)
    {
      BCrypt.Net.BCrypt.Verify(request.Password, DummyHash);
      return null;
    }

    return BCrypt.Net.BCrypt.Verify(request.Password, user.HashedPassword)
      ? this.BuildResponse(user)
      : null;
  }

  private AuthResponse BuildResponse(User user)
  {
    var token = this.tokens.GenerateToken(user);
    return new AuthResponse
    {
      Token = token.Token,
      ExpiresAt = token.ExpiresAt,
      User = this.mapper.Map<UserReadDto>(user),
    };
  }

  private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
