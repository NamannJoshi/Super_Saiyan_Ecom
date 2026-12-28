namespace SuperSaiyanEcom.Application.Options;

public class JwtSettings
{
  public const string SectionName = "Jwt";

  public string Issuer { get; set; } = string.Empty;
  public string Audience { get; set; } = string.Empty;

  /// <summary>Secret used to sign tokens. Keep it out of source control (user-secrets / env var).</summary>
  public string SigningKey { get; set; } = string.Empty;

  /// <summary>Access-token lifetime. Keep it short; the refresh token renews it.</summary>
  public int ExpiryMinutes { get; set; } = 15;

  public int RefreshTokenDays { get; set; } = 7;

  public string CookieName { get; set; } = "refresh_token";

  /// <summary>HttpOnly cookie carrying the access token (Path=/api). JwtBearer reads it when no Authorization header is sent.</summary>
  public string AccessCookieName { get; set; } = "access_token";

  /// <summary>Strict (same-site frontend), Lax, or None (cross-site; requires CookieSecure and extra CSRF checks).</summary>
  public string CookieSameSite { get; set; } = "Strict";

  public bool CookieSecure { get; set; } = true;
}
