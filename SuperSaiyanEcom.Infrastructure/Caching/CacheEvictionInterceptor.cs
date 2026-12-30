using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using SuperSaiyanEcom.Application.Caching;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Caching;

// Evicts cached products/categories whenever they are saved, whoever saved them (admin edit, paid order).
// Eviction waits for the commit: any earlier and a concurrent read could cache the old row again.
// Scoped, one per DbContext. Only async saves are covered, and ExecuteUpdate/raw SQL bypass it: a bulk
// price or stock update must evict its own keys.
public class CacheEvictionInterceptor : SaveChangesInterceptor, IDbTransactionInterceptor
{
  private static readonly TimeSpan EvictionTimeout = TimeSpan.FromSeconds(2);

  private readonly HybridCache cache;
  private readonly ILogger<CacheEvictionInterceptor> logger;
  private readonly HashSet<string> pending = new();

  public CacheEvictionInterceptor(HybridCache cache, ILogger<CacheEvictionInterceptor> logger)
  {
    this.cache = cache;
    this.logger = logger;
  }

  public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
    DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
  {
    if (eventData.Context is { } context)
      await this.CollectKeys(context, cancellationToken);

    return result;
  }

  public override async ValueTask<int> SavedChangesAsync(
    SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
  {
    // Inside a transaction nothing is visible to others yet: TransactionCommittedAsync evicts.
    if (eventData.Context?.Database.CurrentTransaction is null)
      await this.EvictPending();

    return result;
  }

  public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
  {
    if (eventData.Context?.Database.CurrentTransaction is null)
      this.pending.Clear();

    return Task.CompletedTask;
  }

  public Task TransactionCommittedAsync(
    DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default) =>
    this.EvictPending();

  public Task TransactionRolledBackAsync(
    DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
  {
    this.pending.Clear();
    return Task.CompletedTask;
  }

  private async Task CollectKeys(DbContext context, CancellationToken cancellationToken)
  {
    foreach (var entry in context.ChangeTracker.Entries<Product>().Where(e => IsChanged(e.State)))
    {
      this.pending.Add(CacheKeys.Product(entry.Entity.Id));
      this.pending.Add(CacheKeys.LandingPage);
    }

    var categories = context.ChangeTracker.Entries<ProductCategory>().Where(e => IsChanged(e.State)).ToList();
    if (categories.Count == 0) return;

    this.pending.Add(CacheKeys.Categories);

    // Cached products carry the category name, and deleting a category cascades to its products in the
    // database, so their ids have to be read before the save.
    var affected = categories
      .Where(e => e.State == EntityState.Deleted
        || (e.State == EntityState.Modified && e.Property(c => c.Name).IsModified))
      .Select(e => e.Entity.Id)
      .ToList();
    if (affected.Count == 0) return;

    var productIds = await context.Set<Product>()
      .Where(p => affected.Contains(p.CategoryId))
      .Select(p => p.Id)
      .ToListAsync(cancellationToken);

    this.pending.Add(CacheKeys.LandingPage);
    this.pending.UnionWith(productIds.Select(CacheKeys.Product));
  }

  private static bool IsChanged(EntityState state) =>
    state is EntityState.Added or EntityState.Modified or EntityState.Deleted;

  // The data is already committed, so this neither follows the request's cancellation nor throws:
  // a failed eviction leaves an old value until its TTL, but must not fail a paid order.
  private async Task EvictPending()
  {
    if (this.pending.Count == 0) return;

    var keys = this.pending.ToList();
    this.pending.Clear();

    try
    {
      using var timeout = new CancellationTokenSource(EvictionTimeout);
      await Task.WhenAll(keys.Select(key => this.cache.RemoveAsync(key, timeout.Token).AsTask()));
    }
    catch (Exception ex)
    {
      this.logger.LogWarning(ex, "Evicting {Count} cache keys failed; they stay until their TTL.", keys.Count);
    }
  }
}
