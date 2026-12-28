using System.Security.Cryptography;
using System.Text;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Options;

namespace SuperSaiyanEcom.Application.Services;

/// <summary>Signed-upload parameters for the browser, and the check that a product image URL really came from our Cloudinary.</summary>
public static class CloudinaryUploads
{
  public const string AllowedFormats = "jpg,jpeg,png,webp";
  public const int MaxImagesPerProduct = 6;

  private const string Host = "res.cloudinary.com";
  private static readonly string[] Extensions = AllowedFormats.Split(',').Select(f => "." + f).ToArray();

  public static UploadSignatureDto CreateSignature(CloudinarySettings settings, DateTimeOffset now)
  {
    var timestamp = now.ToUnixTimeSeconds();

    // Cloudinary signs the parameters sorted by name as "k=v&k=v", with the secret appended, using SHA-1.
    var toSign = $"allowed_formats={AllowedFormats}&folder={settings.Folder}&timestamp={timestamp}{settings.ApiSecret}";
    var signature = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(toSign))).ToLowerInvariant();

    return new UploadSignatureDto
    {
      CloudName = settings.CloudName,
      ApiKey = settings.ApiKey,
      Timestamp = timestamp,
      Folder = settings.Folder,
      AllowedFormats = AllowedFormats,
      MaxBytes = settings.MaxBytes,
      Signature = signature,
    };
  }

  /// <summary>
  /// Throws ArgumentException (a 400) unless every URL is https, on our Cloudinary account and folder, and an allowed image type.
  /// Only the URLs that are not already stored are checked, so editing a product that has older images still works.
  /// </summary>
  public static void ValidateImageUrls(IReadOnlyCollection<string> urls, IReadOnlyCollection<string> alreadyStored, CloudinarySettings settings)
  {
    if (urls.Count > MaxImagesPerProduct)
      throw new ArgumentException($"A product can have at most {MaxImagesPerProduct} images.");

    foreach (var url in urls.Where(u => !alreadyStored.Contains(u)))
    {
      if (!settings.IsConfigured)
        throw new ArgumentException("Image uploads are not configured on the server.");

      if (!IsOurImage(url, settings))
        throw new ArgumentException($"Image URL is not an uploaded {string.Join('/', Extensions.Select(e => e.TrimStart('.')))} image from this store: {Truncate(url)}");
    }
  }

  private static bool IsOurImage(string url, CloudinarySettings settings)
  {
    if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
    if (uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || uri.UserInfo.Length > 0) return false;
    if (!string.Equals(uri.Host, Host, StringComparison.OrdinalIgnoreCase)) return false;

    var path = uri.AbsolutePath;
    if (!path.StartsWith($"/{settings.CloudName}/image/upload/", StringComparison.Ordinal)) return false;
    if (!path.Contains($"/{settings.Folder}/", StringComparison.Ordinal)) return false;

    return Extensions.Any(ext => path.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
  }

  private static string Truncate(string value) => value.Length <= 80 ? value : value[..80] + "…";
}
