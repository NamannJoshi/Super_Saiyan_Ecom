namespace SuperSaiyanEcom.Application.Options;

public class PasswordResetSettings
{
  public const string SectionName = "PasswordReset";

  /// <summary>Frontend page that hosts the reset form, e.g. https://shop.example.com/reset-password.</summary>
  public string FrontendResetUrl { get; set; } = string.Empty;

  public int TokenMinutes { get; set; } = 30;
}
