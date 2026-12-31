namespace SuperSaiyanEcom.Application.Options;

public enum EmailProvider
{
  Smtp,
  /// <summary>Mailtrap live sending over HTTPS.</summary>
  Mailtrap,
}

public class EmailSettings
{
  public const string SectionName = "Email";

  public EmailProvider Provider { get; set; } = EmailProvider.Smtp;

  // Mailtrap only.
  /// <summary>Keep it out of source control (user-secrets / env var).</summary>
  public string ApiToken { get; set; } = string.Empty;
  public string ApiBaseUrl { get; set; } = "https://send.api.mailtrap.io/";

  // Smtp only.
  public string Host { get; set; } = string.Empty;
  public int Port { get; set; } = 587;

  /// <summary>STARTTLS on the given port (587). Turn off only for local catchers like smtp4dev.</summary>
  public bool UseStartTls { get; set; } = true;

  public string Username { get; set; } = string.Empty;

  /// <summary>Keep it out of source control (user-secrets / env var).</summary>
  public string Password { get; set; } = string.Empty;

  // Every provider.
  public string FromAddress { get; set; } = string.Empty;
  public string FromName { get; set; } = "Super Saiyan Ecom";
}
