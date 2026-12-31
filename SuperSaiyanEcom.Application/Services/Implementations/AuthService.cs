using AutoMapper;
using Microsoft.Extensions.Logging;
using SuperSaiyanEcom.Application.Exceptions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Options;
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
  private readonly IPasswordResetTokenRepository resetTokens;
  private readonly IEmailSender emailSender;
  private readonly PasswordResetSettings resetSettings;
  private readonly ILogger<AuthService> logger;
  private readonly ILoginAttemptTracker loginAttempts;
  private readonly RateLimitSettings rateLimits;

  public AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    IJwtTokenService tokens,
    IMapper mapper,
    IPasswordResetTokenRepository resetTokens,
    IEmailSender emailSender,
    PasswordResetSettings resetSettings,
    ILogger<AuthService> logger,
    ILoginAttemptTracker loginAttempts,
    RateLimitSettings rateLimits)
  {
    this.loginAttempts = loginAttempts;
    this.rateLimits = rateLimits;
    this.users = users;
    this.refreshTokens = refreshTokens;
    this.unitOfWork = unitOfWork;
    this.tokens = tokens;
    this.mapper = mapper;
    this.resetTokens = resetTokens;
    this.emailSender = emailSender;
    this.resetSettings = resetSettings;
    this.logger = logger;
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
    var email = NormalizeEmail(request.Email);

    // Checked before any hashing work, and for unknown emails too, so it reveals nothing.
    if (this.loginAttempts.GetLockout(email) is { } lockout)
      throw new TooManyRequestsException("Too many failed sign-in attempts. Please try again later.", lockout);

    var user = await this.users.GetByEmail(email, cancellationToken);

    if (user is null)
    {
      BCrypt.Net.BCrypt.Verify(request.Password, DummyHash);
      this.loginAttempts.RecordFailure(email);
      return null;
    }

    if (!BCrypt.Net.BCrypt.Verify(request.Password, user.HashedPassword))
    {
      this.loginAttempts.RecordFailure(email);
      return null;
    }

    this.loginAttempts.Reset(email);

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

  public async Task ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
  {
    var user = await this.users.GetByEmail(NormalizeEmail(request.Email), cancellationToken);
    if (user is null) return;

    // One mail per cooldown: stops someone from flooding a victim's inbox. Stored in the DB.
    var cooldownStart = DateTime.UtcNow.AddSeconds(-this.rateLimits.ForgotPasswordCooldownSeconds);
    if (await this.resetTokens.ExistsCreatedAfter(user.Id, cooldownStart, cancellationToken)) return;

    var token = this.tokens.GenerateResetToken();
    var expiresAt = DateTime.UtcNow.AddMinutes(this.resetSettings.TokenMinutes);

    await this.unitOfWork.ExecuteInTransaction(async () =>
    {
      // Only the newest link should work.
      await this.resetTokens.InvalidateForUser(user.Id, cancellationToken);
      await this.resetTokens.Create(new PasswordResetToken(user.Id, token.Hash, expiresAt), cancellationToken);
      await this.resetTokens.SaveChangesAsync(cancellationToken);
    }, cancellationToken);

    // After the commit; a mail failure must not change the response (that would reveal the email exists).
    try
    {
      var link = $"{this.resetSettings.FrontendResetUrl}?userId={user.Id}&token={Uri.EscapeDataString(token.Token)}";
      this.logger.LogInformation("Sending password-reset email for user {UserId}.", user.Id);

      // Not the request's token: closing the page must not cancel the mail. The sender has its own timeout.
      await this.emailSender.Send(user.Email, "Reset your password", BuildResetEmail(link, this.resetSettings.TokenMinutes), CancellationToken.None);
      this.logger.LogInformation("The email provider accepted the password-reset email for user {UserId}.", user.Id);
    }
    catch (Exception ex)
    {
      this.logger.LogError(ex, "Failed to send password-reset email for user {UserId}.", user.Id);
    }
  }

  public async Task<bool> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken = default)
  {
    var stored = await this.resetTokens.GetByHash(this.tokens.HashRefreshToken(request.Token), cancellationToken);
    if (stored is null || stored.UserId != request.UserId || !stored.IsActive(DateTime.UtcNow))
      return false;

    var user = await this.users.GetById(new object[] { stored.UserId }, cancellationToken);
    if (user is null) return false;

    var hash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, WorkFactor);
    var succeeded = false;

    await this.unitOfWork.ExecuteInTransaction(async () =>
    {
      // Atomic: a parallel request using the same link loses the race and changes nothing.
      if (!await this.resetTokens.TryMarkUsed(stored.Id, cancellationToken)) return;

      user.HashedPassword = hash;
      await this.users.SaveChangesAsync(cancellationToken);

      // Whoever held the old password (or a stolen session) must sign in again.
      await this.refreshTokens.RevokeAllForUser(user.Id, cancellationToken);
      succeeded = true;
    }, cancellationToken);

    return succeeded;
  }

  private static string BuildResetEmail(string link, int minutes) =>
    $"<p>We received a request to reset your password.</p>" +
    $"<p><a href=\"{System.Net.WebUtility.HtmlEncode(link)}\">Reset your password</a></p>" +
    $"<p>This link expires in {minutes} minutes and can be used once. If you didn't ask for this, ignore this email.</p>";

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
      ExpiresAt = access.ExpiresAt,
      User = this.mapper.Map<UserReadDto>(user),
    };
    return new AuthResult(response, access.Token, refresh.Token, refresh.ExpiresAt);
  }

  private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
