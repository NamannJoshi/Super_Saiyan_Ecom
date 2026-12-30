using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using SuperSaiyanEcom.Application.Caching;
using SuperSaiyanEcom.Infrastructure.Caching;

namespace SuperSaiyanEcom.Infrastructure.Extensions;

public static class CacheExtensions
{
  // Bump the version when a cached DTO changes shape, so old entries are ignored after a deploy.
  private const string KeyPrefix = "sse:v1:";

  // Redis is optional: without ConnectionStrings:Redis every read simply goes to its source.
  // Takes the rediss:// URL Upstash shows (the TCP one, not the REST URL/token) or a StackExchange.Redis
  // string. It contains the password, so keep it out of appsettings:
  //   dotnet user-secrets set "ConnectionStrings:Redis" "rediss://default:<password>@<name>.upstash.io:6379"
  // (or the ConnectionStrings__Redis environment variable).
  public static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration config)
  {
    var connString = config.GetConnectionString("Redis");

    if (!string.IsNullOrWhiteSpace(connString))
    {
      var redis = ParseConnection(connString.Trim());
      // A dead Redis must cost a request little: start without it and fail fast while disconnected.
      // The timeouts leave room for a hosted Redis (TLS handshake, another region).
      redis.AbortOnConnectFail = false;
      redis.ConnectTimeout = 3000;
      redis.AsyncTimeout = 1000;
      redis.SyncTimeout = 1000;
      redis.BacklogPolicy = BacklogPolicy.FailFast;

      services.AddStackExchangeRedisCache(options =>
      {
        options.ConfigurationOptions = redis;
        options.InstanceName = KeyPrefix;
      });
    }

    // Redis only, no in-process copy: an eviction is then seen by every instance at once.
    // Don't use tags for the same reason (tag invalidations are remembered per process).
    services.AddHybridCache(options => options.DefaultEntryOptions = new HybridCacheEntryOptions
    {
      Flags = HybridCacheEntryFlags.DisableLocalCache,
    });

    services.AddSingleton<ReadCache>();
    services.AddScoped<CacheEvictionInterceptor>();
    return services;
  }

  // StackExchange.Redis has its own "host:port,password=..." format, so redis(s):// URLs are converted here.
  private static ConfigurationOptions ParseConnection(string connString)
  {
    if (!connString.StartsWith("redis://", StringComparison.OrdinalIgnoreCase)
      && !connString.StartsWith("rediss://", StringComparison.OrdinalIgnoreCase))
      return ConfigurationOptions.Parse(connString);

    // The value is left out of the message: it contains the password.
    if (!Uri.TryCreate(connString, UriKind.Absolute, out var uri))
      throw new InvalidOperationException("ConnectionStrings:Redis is not a valid redis:// or rediss:// URL.");

    var options = new ConfigurationOptions { Ssl = uri.Scheme == "rediss" };
    options.EndPoints.Add(uri.Host, uri.Port > 0 ? uri.Port : 6379);

    var credentials = uri.UserInfo.Split(':', 2);
    if (credentials.Length == 2)
    {
      if (credentials[0].Length > 0) options.User = Uri.UnescapeDataString(credentials[0]);
      options.Password = Uri.UnescapeDataString(credentials[1]);
    }

    return options;
  }
}
