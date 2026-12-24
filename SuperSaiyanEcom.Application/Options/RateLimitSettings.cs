namespace SuperSaiyanEcom.Application.Options;

/// <summary>At most <see cref="Permits"/> requests per <see cref="WindowSeconds"/>.</summary>
public class RateLimitRule
{
  public RateLimitRule() { }

  public RateLimitRule(int permits, int windowSeconds)
  {
    this.Permits = permits;
    this.WindowSeconds = windowSeconds;
  }

  public int Permits { get; set; }
  public int WindowSeconds { get; set; }
}

/// <summary>
/// Every number behind the rate limits. Defaults are starting points; override them in the
/// "RateLimiting" section of appsettings so they can be tuned without a redeploy.
/// </summary>
public class RateLimitSettings
{
  public const string SectionName = "RateLimiting";

  // Per client IP, anonymous endpoints.
  public RateLimitRule Login { get; set; } = new(10, 60);
  public RateLimitRule Register { get; set; } = new(5, 3600);
  public RateLimitRule ForgotPassword { get; set; } = new(5, 900);
  public RateLimitRule ResetPassword { get; set; } = new(10, 900);
  public RateLimitRule Refresh { get; set; } = new(30, 60);
  public RateLimitRule Catalog { get; set; } = new(60, 60);
  public RateLimitRule PublicRead { get; set; } = new(120, 60);
  // Hybrid search: every call can cost an embedding-API request, so tighter than Catalog.
  public RateLimitRule Search { get; set; } = new(30, 60);

  // Per user id: checkout, payment start, order cancel.
  public RateLimitRule Checkout { get; set; } = new(5, 60);

  // Catch-all token buckets (burst allowed, sustained rate per minute).
  public int UserRequestsPerMinute { get; set; } = 120;
  public int AnonymousRequestsPerMinute { get; set; } = 300;

  // Failed logins per email before it is locked out for LoginLockoutMinutes.
  public int LoginMaxFailuresPerEmail { get; set; } = 5;
  public int LoginLockoutMinutes { get; set; } = 15;

  // Minimum gap between two reset emails for the same account.
  public int ForgotPasswordCooldownSeconds { get; set; } = 60;
}
