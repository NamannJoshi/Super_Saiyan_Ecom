namespace SuperSaiyanEcom.Application.Caching;

// Keys shared by the cached reads and CacheEvictionInterceptor.
public static class CacheKeys
{
  // The storefront's page size. Only this size is cached, so callers can't create a key per limit.
  public const int LandingPageSize = 24;

  public const string LandingPage = "catalog:first:24";
  public const string Categories = "categories";

  public static string Product(Guid id) => $"product:{id}";

  // Recommended product ids only, no product data. Not evicted: the TTL is enough.
  public static string RelatedProducts(Guid id) => $"related:{id}";
}
