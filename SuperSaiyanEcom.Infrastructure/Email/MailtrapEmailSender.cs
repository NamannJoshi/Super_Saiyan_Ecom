using System.Net.Http.Json;
using System.Text.Json.Serialization;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Infrastructure.Email;

// Mailtrap live sending API: POST {ApiBaseUrl}/api/send. HTTPS, so it works on hosts that block SMTP ports.
public class MailtrapEmailSender : IEmailSender
{
  private const int MaxErrorLength = 500;

  private readonly HttpClient http;
  private readonly EmailSettings settings;

  public MailtrapEmailSender(HttpClient http, EmailSettings settings)
  {
    this.http = http;
    this.settings = settings;
  }

  public async Task Send(string toAddress, string subject, string htmlBody, CancellationToken cancellationToken = default)
  {
    var request = new SendRequest(
      new Address(this.settings.FromAddress, this.settings.FromName),
      new[] { new Recipient(toAddress) },
      subject,
      htmlBody);

    using var response = await this.http.PostAsJsonAsync("api/send", request, cancellationToken);
    if (response.IsSuccessStatusCode) return;

    // Mailtrap explains rejections in the body (bad token, unverified domain, ...).
    var error = await response.Content.ReadAsStringAsync(cancellationToken);
    if (error.Length > MaxErrorLength) error = error[..MaxErrorLength];
    throw new HttpRequestException($"Mailtrap rejected the email ({(int)response.StatusCode}): {error}", null, response.StatusCode);
  }

  private sealed record SendRequest(
    [property: JsonPropertyName("from")] Address From,
    [property: JsonPropertyName("to")] Recipient[] To,
    [property: JsonPropertyName("subject")] string Subject,
    [property: JsonPropertyName("html")] string Html);

  private sealed record Address(
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("name")] string Name);

  private sealed record Recipient([property: JsonPropertyName("email")] string Email);
}
