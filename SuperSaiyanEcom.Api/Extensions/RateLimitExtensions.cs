using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace SuperSaiyanEcom.Api.Extensions;

public static class RateLimitPolicies
{
  public const string PasswordReset = "password-reset";
}

public static class RateLimitExtensions
{
  public static IServiceCollection AddAppRateLimiting(this IServiceCollection services)
  {
    services.AddRateLimiter(options =>
    {
      options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

      // Per client IP; stops email-bombing a victim and brute-forcing reset tokens.
      options.AddPolicy(RateLimitPolicies.PasswordReset, context =>
        RateLimitPartition.GetFixedWindowLimiter(
          context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
          _ => new FixedWindowRateLimiterOptions
          {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(15),
            QueueLimit = 0,
          }));
    });

    return services;
  }
}
