using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

namespace SuperSaiyanEcom.Application.Caching;

// Cached reads for display only. Anything that decides a price or stock (cart, checkout, admin edits)
// must read the database instead.
public class ReadCache
{
  private readonly HybridCache cache;
  private readonly IServiceScopeFactory scopes;

  public ReadCache(HybridCache cache, IServiceScopeFactory scopes)
  {
    this.cache = cache;
    this.scopes = scopes;
  }

  // Concurrent misses share one `load`, which can outlive the request that started it. So it gets
  // TService from its own scope: the request's DbContext may already be disposed.
  public async Task<T> Get<TService, T>(
    string key,
    TimeSpan ttl,
    Func<TService, CancellationToken, Task<T>> load,
    CancellationToken cancellationToken = default) where TService : notnull
  {
    return await this.cache.GetOrCreateAsync(
      key,
      async token =>
      {
        await using var scope = this.scopes.CreateAsyncScope();
        return await load(scope.ServiceProvider.GetRequiredService<TService>(), token);
      },
      new HybridCacheEntryOptions { Expiration = ttl },
      cancellationToken: cancellationToken);
  }
}
