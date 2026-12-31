using Microsoft.Extensions.Options;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.BackgroundServices;

public class EmailOutboxOptions
{
  public const string SectionName = "EmailOutbox";

  public bool Enabled { get; set; } = true;
  public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(15);
  public int BatchSize { get; set; } = 10;
  // With doubling delays, 8 attempts span about two hours.
  public int MaxAttempts { get; set; } = 8;
  // Sent emails hold customer names and addresses, so they aren't kept forever.
  public TimeSpan KeepSentFor { get; set; } = TimeSpan.FromDays(30);
}

// Sends the emails queued in outbox_emails.
public class EmailOutboxWorker : BackgroundService
{
  private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(1);

  private readonly IServiceScopeFactory scopeFactory;
  private readonly EmailOutboxOptions options;
  private readonly ILogger<EmailOutboxWorker> logger;

  public EmailOutboxWorker(IServiceScopeFactory scopeFactory, IOptions<EmailOutboxOptions> options, ILogger<EmailOutboxWorker> logger)
  {
    this.scopeFactory = scopeFactory;
    this.options = options.Value;
    this.logger = logger;
  }

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    if (!this.options.Enabled)
    {
      this.logger.LogInformation("Email outbox is disabled; queued emails are not sent.");
      return;
    }

    var nextCleanup = DateTime.UtcNow;
    using var timer = new PeriodicTimer(this.options.Interval);

    do
    {
      try
      {
        await using var scope = this.scopeFactory.CreateAsyncScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IEmailOutboxService>();

        // Drain the backlog; failed emails are rescheduled, so this ends.
        while (await outbox.SendDue(this.options.BatchSize, this.options.MaxAttempts, stoppingToken) > 0) { }

        if (DateTime.UtcNow >= nextCleanup)
        {
          await outbox.DeleteSentBefore(DateTime.UtcNow - this.options.KeepSentFor, stoppingToken);
          nextCleanup = DateTime.UtcNow + CleanupInterval;
        }
      }
      catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
      {
        break;
      }
      catch (Exception ex)
      {
        // Never let one failed run kill the worker; the next tick retries.
        this.logger.LogError(ex, "Email outbox run failed.");
      }
    }
    while (await WaitNext(timer, stoppingToken));
  }

  private static async Task<bool> WaitNext(PeriodicTimer timer, CancellationToken cancellationToken)
  {
    try { return await timer.WaitForNextTickAsync(cancellationToken); }
    catch (OperationCanceledException) { return false; }
  }
}
