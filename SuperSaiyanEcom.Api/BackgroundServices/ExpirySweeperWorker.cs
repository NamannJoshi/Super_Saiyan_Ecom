using Microsoft.Extensions.Options;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.BackgroundServices;

public class ExpirySweeperOptions
{
  public const string SectionName = "ExpirySweeper";

  public bool Enabled { get; set; } = true;
  public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(1);
  // Extra wait after Order.ExpiresAt before cancelling, so an in-flight payment webhook can land first.
  public TimeSpan OrderGracePeriod { get; set; } = TimeSpan.FromMinutes(2);
  public int BatchSize { get; set; } = 200;
}

public class ExpirySweeperWorker: BackgroundService
{
  private readonly IServiceScopeFactory scopeFactory;
  private readonly ExpirySweeperOptions options;
  private readonly ILogger<ExpirySweeperWorker> logger;

  public ExpirySweeperWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<ExpirySweeperOptions> options,
    ILogger<ExpirySweeperWorker> logger)
  {
    this.scopeFactory = scopeFactory;
    this.options = options.Value;
    this.logger = logger;
  }

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    if (!this.options.Enabled)
    {
      this.logger.LogInformation("Expiry sweeper is disabled.");
      return;
    }

    using var timer = new PeriodicTimer(this.options.Interval);

    do
    {
      try
      {
        // A fresh scope per tick: the DbContext and repositories are scoped.
        await using var scope = this.scopeFactory.CreateAsyncScope();
        var sweeper = scope.ServiceProvider.GetRequiredService<IExpirySweeperService>();

        var result = await sweeper.Sweep(DateTime.UtcNow, this.options.OrderGracePeriod, this.options.BatchSize, stoppingToken);

        if (result.OrdersCancelled > 0 || result.OrdersDeleted > 0 || result.ReservationsReleased > 0 || result.RefreshTokensDeleted > 0 || result.PasswordResetTokensDeleted > 0)
        {
          this.logger.LogInformation(
            "Expiry sweep: cancelled {Cancelled} and deleted {Deleted} abandoned order(s), released {Reservations} expired reservation(s), deleted {RefreshTokens} expired refresh token(s) and {ResetTokens} expired reset token(s).",
            result.OrdersCancelled, result.OrdersDeleted, result.ReservationsReleased, result.RefreshTokensDeleted, result.PasswordResetTokensDeleted);
        }
      }
      catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
      {
        break;
      }
      catch (Exception ex)
      {
        // Never let one failed sweep kill the worker; the next tick retries.
        this.logger.LogError(ex, "Expiry sweep failed.");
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
