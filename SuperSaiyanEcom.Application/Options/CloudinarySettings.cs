namespace SuperSaiyanEcom.Application.Options;

public class CloudinarySettings
{
  public const string SectionName = "Cloudinary";

  public string CloudName { get; set; } = string.Empty;
  public string ApiKey { get; set; } = string.Empty;

  /// <summary>Keep it out of source control (user-secrets / env var Cloudinary__ApiSecret). Never sent to the browser.</summary>
  public string ApiSecret { get; set; } = string.Empty;

  /// <summary>Cloudinary folder product images are uploaded to.</summary>
  public string Folder { get; set; } = "products";

  /// <summary>Largest accepted image. Enforced by the SPA before uploading and by Cloudinary via the signed upload.</summary>
  public int MaxBytes { get; set; } = 5 * 1024 * 1024;

  public bool IsConfigured =>
    !string.IsNullOrWhiteSpace(this.CloudName) && !string.IsNullOrWhiteSpace(this.ApiKey) && !string.IsNullOrWhiteSpace(this.ApiSecret);
}
