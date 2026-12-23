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
  private readonly IRefreshTokenRepository refreshTokens;
  private readonly IUnitOfWork unitOfWork;
  private readonly IJwtTokenService tokens;
  private readonly IMapper mapper;

  public AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    IJwtTokenService tokens,
    IMapper mapper)
  {
    this.users = users;
    this.refreshTokens = refreshTokens;
    this.unitOfWork = unitOfWork;
    this.tokens = tokens;
    this.mapper = mapper;
  }

  public async Task<AuthResult> Register(RegisterRequest request, CancellationToken cancellationToken = default)
  {
    var email = NormalizeEmail(request.Email);

    if (await this.users.EmailExists(email, cancellationToken))
      throw new ConflictException("Email is already registered.");

    var hash = BCrypt.Net.BCrypt.HashPassword(request.Password, WorkFactor);
    var user = new User(request.Username.Trim(), email, hash);

    AuthResult? result = null;
    await this.unitOfWork.ExecuteInTransaction(async () =>
    {
      await this.users.Create(user, cancellationToken);
      // The user row must exist before the refresh token's foreign key points at it.
      await this.users.SaveChangesAsync(cancellationToken);
      result = await this.IssueTokens(user, Guid.NewGuid(), cancellationToken);
    }, cancellationToken);

    return result!;
  }

  public async Task<AuthResult?> Login(LoginRequest request, CancellationToken cancellationToken = default)
  {
    var user = await this.users.GetByEmail(NormalizeEmail(request.Email), cancellationToken);

    if (user is null)
    {
      BCrypt.Net.BCrypt.Verify(request.Password, DummyHash);
      return null;
    }

    if (!BCrypt.Net.BCrypt.Verify(request.Password, user.HashedPassword))
      return null;

    // Every login starts a new family (one per device/session).
    return await this.IssueTokens(user, Guid.NewGuid(), cancellationToken);
  }

  public async Task<AuthResult?> Refresh(string rawRefreshToken, CancellationToken cancellationToken = default)
  {
    var stored = await this.refreshTokens.GetByHash(this.tokens.HashRefreshToken(rawRefreshToken), cancellationToken);
    if (stored is null) return null;

    // A revoked token being presented again means it leaked (or the client raced itself):
    // kill the whole chain so nobody holding a descendant can keep going.
    if (stored.RevokedAt is not null)
    {
      await this.refreshTokens.RevokeFamily(stored.FamilyId, cancellationToken);
      return null;
    }

    if (stored.ExpiresAt <= DateTime.UtcNow) return null;

    // Re-load the user so role changes apply and deleted users are rejected.
    var user = await this.users.GetById(new object[] { stored.UserId }, cancellationToken);
    if (user is null) return null;

    AuthResult? result = null;
    await this.unitOfWork.ExecuteInTransaction(async () =>
    {
      var next = this.tokens.GenerateRefreshToken();
      var nextEntity = new RefreshToken(user.Id, stored.FamilyId, next.Hash, next.ExpiresAt);

      // Atomic: if a parallel request revoked it first, we lose the race and issue nothing.
      if (!await this.refreshTokens.TryRevoke(stored.Id, nextEntity.Id, cancellationToken)) return;

      await this.refreshTokens.Create(nextEntity, cancellationToken);
      await this.refreshTokens.SaveChangesAsync(cancellationToken);
      result = this.BuildResult(user, next);
    }, cancellationToken);

    if (result is null)
      await this.refreshTokens.RevokeFamily(stored.FamilyId, cancellationToken);

    return result;
  }

  public async Task Logout(string rawRefreshToken, CancellationToken cancellationToken = default)
  {
    var stored = await this.refreshTokens.GetByHash(this.tokens.HashRefreshToken(rawRefreshToken), cancellationToken);
    if (stored is null) return;

    await this.refreshTokens.RevokeFamily(stored.FamilyId, cancellationToken);
  }

  private async Task<AuthResult> IssueTokens(User user, Guid familyId, CancellationToken cancellationToken)
  {
    var refresh = this.tokens.GenerateRefreshToken();
    await this.refreshTokens.Create(new RefreshToken(user.Id, familyId, refresh.Hash, refresh.ExpiresAt), cancellationToken);
    await this.refreshTokens.SaveChangesAsync(cancellationToken);
    return this.BuildResult(user, refresh);
  }

  private AuthResult BuildResult(User user, RefreshTokenResult refresh)
  {
    var access = this.tokens.GenerateToken(user);
    var response = new AuthResponse
    {
      Token = access.Token,
      ExpiresAt = access.ExpiresAt,
      User = this.mapper.Map<UserReadDto>(user),
    };
    return new AuthResult(response, refresh.Token, refresh.ExpiresAt);
  }

  private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
