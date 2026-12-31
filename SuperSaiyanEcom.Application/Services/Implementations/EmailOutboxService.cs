using Microsoft.Extensions.Logging;
using SuperSaiyanEcom.Application.RepoInterfaces;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class EmailOutboxService : IEmailOutboxService
{
  // Per email. Covers a whole batch of slow sends (each sender gives up after 10 seconds).
  private static readonly TimeSpan LeasePerEmail = TimeSpan.FromSeconds(30);

  private readonly IOutboxEmailRepository outbox;
  private readonly IEmailSender sender;
  private readonly ILogger<EmailOutboxService> logger;

  public EmailOutboxService(IOutboxEmailRepository outbox, IEmailSender sender, ILogger<EmailOutboxService> logger)
  {
    this.outbox = outbox;
    this.sender = sender;
    this.logger = logger;
  }

  public async Task<int> SendDue(int batchSize, int maxAttempts, CancellationToken cancellationToken = default)
  {
    var now = DateTime.UtcNow;
    var emails = await this.outbox.ClaimDue(now, now + LeasePerEmail * batchSize, maxAttempts, batchSize, cancellationToken);

    foreach (var email in emails)
    {
      try
      {
        await this.sender.Send(email.ToAddress, email.Subject, email.HtmlBody, cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        throw; // Shutting down: the rest of the batch becomes due again when the lease ends.
      }
      catch (Exception ex)
      {
        // 1, 2, 4, 8... minutes.
        var delay = TimeSpan.FromMinutes(Math.Pow(2, email.Attempts - 1));
        await this.outbox.MarkFailed(email.Id, ex.Message, DateTime.UtcNow + delay, cancellationToken);

        if (email.Attempts >= maxAttempts)
          this.logger.LogError(ex, "Giving up on email {EmailId} after {Attempts} attempts.", email.Id, email.Attempts);
        else
          this.logger.LogWarning(ex, "Email {EmailId} failed (attempt {Attempts}); retrying in {Delay}.", email.Id, email.Attempts, delay);
        continue;
      }

      // Not cancellable: it was sent, so a shutdown here must not cause a second copy.
      await this.outbox.MarkSent(email.Id, CancellationToken.None);
      this.logger.LogInformation("Sent email {EmailId}.", email.Id);
    }

    return emails.Count;
  }

  public Task<int> DeleteSentBefore(DateTime cutoff, CancellationToken cancellationToken = default) =>
    this.outbox.DeleteSentBefore(cutoff, cancellationToken);
}
