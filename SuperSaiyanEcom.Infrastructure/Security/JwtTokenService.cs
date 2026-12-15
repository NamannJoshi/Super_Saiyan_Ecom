using System.Security.Claims;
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
}
