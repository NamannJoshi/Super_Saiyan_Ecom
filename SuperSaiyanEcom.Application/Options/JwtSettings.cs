namespace SuperSaiyanEcom.Application.Options;

public class JwtSettings
{
  public const string SectionName = "Jwt";

  public string Issuer { get; set; } = string.Empty;
  public string Audience { get; set; } = string.Empty;

  /// <summary>Secret used to sign tokens. Keep it out of source control (user-secrets / env var).</summary>
  public string SigningKey { get; set; } = string.Empty;

  public int ExpiryMinutes { get; set; } = 60;
}
