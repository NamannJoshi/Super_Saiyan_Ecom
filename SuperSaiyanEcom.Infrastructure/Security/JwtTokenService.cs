using System.Security.Claims;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Security;

public class JwtTokenService : IJwtTokenService
{
  private readonly JwtSettings settings;
  private readonly JsonWebTokenHandler handler = new();
  private readonly SigningCredentials credentials;

  public JwtTokenService(JwtSettings settings)
  {
    this.settings = settings;
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
    this.credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
  }

  public TokenResult GenerateToken(User user)
  {
    var expiresAt = DateTime.UtcNow.AddMinutes(this.settings.ExpiryMinutes);

    var descriptor = new SecurityTokenDescriptor
    {
      Subject = new ClaimsIdentity(new[]
      {
        new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new Claim(JwtRegisteredClaimNames.Email, user.Email),
        new Claim("name", user.Username),
        new Claim("role", user.Role.ToString()),
      }),
      Issuer = this.settings.Issuer,
      Audience = this.settings.Audience,
      Expires = expiresAt,
      SigningCredentials = this.credentials,
    };

    return new TokenResult(this.handler.CreateToken(descriptor), expiresAt);
  }

  public RefreshTokenResult GenerateRefreshToken()
  {
    var raw = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(64));
    var expiresAt = DateTime.UtcNow.AddDays(this.settings.RefreshTokenDays);
    return new RefreshTokenResult(raw, this.HashRefreshToken(raw), expiresAt);
  }

  public ResetTokenResult GenerateResetToken()
  {
    var raw = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
    return new ResetTokenResult(raw, this.HashRefreshToken(raw));
  }

  // The token is 512 random bits, so a fast unsalted hash is fine (nothing to brute-force).
  public string HashRefreshToken(string rawToken)
  {
    return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
  }
}
