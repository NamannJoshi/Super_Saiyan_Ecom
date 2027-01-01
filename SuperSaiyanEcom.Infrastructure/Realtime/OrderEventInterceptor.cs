using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Infrastructure.Realtime;

// Broadcasts queued order events once they are committed, and drops them if the change is rolled back.
// Scoped, one per DbContext. Only async saves are covered (same rules as CacheEvictionInterceptor).
public class OrderEventInterceptor : SaveChangesInterceptor, IDbTransactionInterceptor
{
  private static readonly TimeSpan BroadcastTimeout = TimeSpan.FromSeconds(2);

  private readonly OrderEventQueue queue;
  private readonly IOrderBroadcaster broadcaster;
  private readonly ILogger<OrderEventInterceptor> logger;

  public OrderEventInterceptor(OrderEventQueue queue, IOrderBroadcaster broadcaster, ILogger<OrderEventInterceptor> logger)
  {
    this.queue = queue;
    this.broadcaster = broadcaster;
    this.logger = logger;
  }

  public override async ValueTask<int> SavedChangesAsync(
    SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
  {
    // Inside a transaction nothing is visible to others yet: TransactionCommittedAsync broadcasts.
    if (eventData.Context?.Database.CurrentTransaction is null)
      await this.BroadcastPending();

    return result;
  }

  public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
  {
    if (eventData.Context?.Database.CurrentTransaction is null)
      this.queue.Clear();

    return Task.CompletedTask;
  }

  public Task TransactionCommittedAsync(
    DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default) =>
    this.BroadcastPending();

  public Task TransactionRolledBackAsync(
    DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
  {
    this.queue.Clear();
    return Task.CompletedTask;
  }

  // The data is already committed, so this neither follows the request's cancellation nor throws:
  // a lost push only means a page stays stale until it is reloaded.
  private async Task BroadcastPending()
  {
    var events = this.queue.TakeAll();
    if (events.Count == 0) return;

    try
    {
      using var timeout = new CancellationTokenSource(BroadcastTimeout);
      await Task.WhenAll(events.Select(e => this.broadcaster.Broadcast(e, timeout.Token)));
    }
    catch (Exception ex)
    {
      this.logger.LogWarning(ex, "Broadcasting {Count} order event(s) failed.", events.Count);
    }
  }
}
