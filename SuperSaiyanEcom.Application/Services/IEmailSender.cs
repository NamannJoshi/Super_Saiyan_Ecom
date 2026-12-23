namespace SuperSaiyanEcom.Application.Services;

public interface IEmailSender
{
  Task Send(string toAddress, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
