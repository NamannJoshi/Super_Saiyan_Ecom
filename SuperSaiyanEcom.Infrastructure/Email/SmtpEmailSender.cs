using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Infrastructure.Email;

public class SmtpEmailSender : IEmailSender
{
  private readonly EmailSettings settings;

  public SmtpEmailSender(EmailSettings settings)
  {
    this.settings = settings;
  }

  public async Task Send(string toAddress, string subject, string htmlBody, CancellationToken cancellationToken = default)
  {
    var message = new MimeMessage();
    message.From.Add(new MailboxAddress(this.settings.FromName, this.settings.FromAddress));
    message.To.Add(MailboxAddress.Parse(toAddress));
    message.Subject = subject;
    message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

    using var client = new SmtpClient();
    var security = this.settings.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None;
    await client.ConnectAsync(this.settings.Host, this.settings.Port, security, cancellationToken);

    if (!string.IsNullOrEmpty(this.settings.Username))
      await client.AuthenticateAsync(this.settings.Username, this.settings.Password, cancellationToken);

    await client.SendAsync(message, cancellationToken);
    await client.DisconnectAsync(true, cancellationToken);
  }
}
