using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Infrastructure.Security;

namespace SuperSaiyanEcom.Api.Extensions;

public static class RateLimitPolicies
{
  public const string Login = "login";
  public const string Register = "register";
  public const string ForgotPassword = "forgot-password";
  public const string ResetPassword = "reset-password";
  public const string Refresh = "refresh";
  public const string Checkout = "checkout";
  public const string Catalog = "catalog";
  public const string PublicRead = "public-read";
}

public static class RateLimitExtensions
{
  public static IServiceCollection AddAppRateLimiting(this IServiceCollection services, IConfiguration config)
  {
    var settings = config.GetSection(RateLimitSettings.SectionName).Get<RateLimitSettings>() ?? new RateLimitSettings();

    services.AddSingleton(settings);
    services.AddSingleton<ILoginAttemptTracker, InMemoryLoginAttemptTracker>();

    services.AddRateLimiter(options =>
    {
      options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
      options.OnRejected = WriteRejection;

      // Catch-all behind the named policies (both apply to a request). Authenticated callers get
      // their own bucket by user id; anonymous ones share by client IP.
      options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
      {
        // Stripe's webhook (signature-verified, retried by Stripe) must never be throttled.
        if (context.GetEndpoint()?.Metadata.GetMetadata<DisableRateLimitingAttribute>() is not null)
          return RateLimitPartition.GetNoLimiter("exempt");

        var authenticated = context.User.TryGetUserId(out var userId);
        var perMinute = authenticated ? settings.UserRequestsPerMinute : settings.AnonymousRequestsPerMinute;
        var key = authenticated ? $"user:{userId}" : $"ip:{ClientKey(context)}";

        return RateLimitPartition.GetTokenBucketLimiter(key, _ => new TokenBucketRateLimiterOptions
        {
          TokenLimit = perMinute,
          TokensPerPeriod = 1,
          ReplenishmentPeriod = TimeSpan.FromSeconds(60.0 / perMinute),
          QueueLimit = 0,
          AutoReplenishment = true,
        });
      });

      // Anonymous endpoints: per client IP.
      AddIpPolicy(options, RateLimitPolicies.Login, settings.Login);
      AddIpPolicy(options, RateLimitPolicies.Register, settings.Register);
      AddIpPolicy(options, RateLimitPolicies.ForgotPassword, settings.ForgotPassword);
      AddIpPolicy(options, RateLimitPolicies.ResetPassword, settings.ResetPassword);
      AddIpPolicy(options, RateLimitPolicies.Refresh, settings.Refresh);
      AddIpPolicy(options, RateLimitPolicies.PublicRead, settings.PublicRead);

      // Browsing is cheap; a request with `search` can cost an embedding-API call, so it gets the
      // tighter Search rule in its own bucket.
      options.AddPolicy(RateLimitPolicies.Catalog, context =>
        string.IsNullOrWhiteSpace(context.Request.Query["search"])
          ? FixedWindow($"ip:{ClientKey(context)}", settings.Catalog)
          : FixedWindow($"ip:{ClientKey(context)}:search", settings.Search));

      // Expensive for us (inventory reservations, Stripe calls): per user.
      options.AddPolicy(RateLimitPolicies.Checkout, context =>
        FixedWindow(context.User.TryGetUserId(out var id) ? $"user:{id}" : $"ip:{ClientKey(context)}", settings.Checkout));
    });

    return services;
  }

  private static void AddIpPolicy(RateLimiterOptions options, string name, RateLimitRule rule)
  {
    options.AddPolicy(name, context => FixedWindow($"ip:{ClientKey(context)}", rule));
  }

  private static RateLimitPartition<string> FixedWindow(string key, RateLimitRule rule)
  {
    return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
    {
      PermitLimit = rule.Permits,
      Window = TimeSpan.FromSeconds(rule.WindowSeconds),
      QueueLimit = 0,
    });
  }

  // IPv6 clients usually own a whole /64, so rotating the lower half must not dodge the limit.
  private static string ClientKey(HttpContext context)
  {
    var ip = context.Connection.RemoteIpAddress;
    if (ip is null) return "unknown";

    if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();

    if (ip.AddressFamily == AddressFamily.InterNetworkV6)
    {
      var bytes = ip.GetAddressBytes();
      Array.Clear(bytes, 8, 8);
      return $"{new IPAddress(bytes)}/64";
    }

    return ip.ToString();
  }

  private static async ValueTask WriteRejection(OnRejectedContext context, CancellationToken cancellationToken)
  {
    var http = context.HttpContext;
    http.Response.StatusCode = StatusCodes.Status429TooManyRequests;

    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
      http.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

    await http.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
    {
      HttpContext = http,
      ProblemDetails = new ProblemDetails
      {
        Status = StatusCodes.Status429TooManyRequests,
        Title = "Too many requests",
        Detail = "You are sending requests too quickly. Please slow down and try again shortly.",
      },
    });
  }
}
