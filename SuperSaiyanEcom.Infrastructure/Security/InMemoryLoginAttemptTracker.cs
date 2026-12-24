using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Infrastructure.Security;

public class InMemoryLoginAttemptTracker : ILoginAttemptTracker
{
  private const int PurgeThreshold = 10_000;

  private sealed class Entry
  {
    public int Failures;
    public DateTime WindowEndsAt;
  }

  private readonly ConcurrentDictionary<string, Entry> entries = new();
  private readonly RateLimitSettings settings;

  public InMemoryLoginAttemptTracker(RateLimitSettings settings)
  {
    this.settings = settings;
  }

  public TimeSpan? GetLockout(string normalizedEmail)
  {
    if (!this.entries.TryGetValue(Key(normalizedEmail), out var entry)) return null;

    lock (entry)
    {
      var remaining = entry.WindowEndsAt - DateTime.UtcNow;
      if (remaining <= TimeSpan.Zero) return null;
      return entry.Failures >= this.settings.LoginMaxFailuresPerEmail ? remaining : null;
    }
  }

  public void RecordFailure(string normalizedEmail)
  {
    this.PurgeIfLarge();

    var now = DateTime.UtcNow;
    var entry = this.entries.GetOrAdd(Key(normalizedEmail), _ => new Entry { WindowEndsAt = now });

    lock (entry)
    {
      // A new window starts at the first failure after the previous one ended.
      if (entry.WindowEndsAt <= now)
      {
        entry.Failures = 0;
        entry.WindowEndsAt = now.AddMinutes(this.settings.LoginLockoutMinutes);
      }

      entry.Failures++;
    }
  }

  public void Reset(string normalizedEmail)
  {
    this.entries.TryRemove(Key(normalizedEmail), out _);
  }

  // Hashed so the map never holds raw email addresses.
  private static string Key(string email) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(email)));

  // Expired windows are dead weight; sweep them once the map gets big.
  private void PurgeIfLarge()
  {
    if (this.entries.Count < PurgeThreshold) return;

    var now = DateTime.UtcNow;
    foreach (var pair in this.entries)
    {
      if (pair.Value.WindowEndsAt <= now)
        this.entries.TryRemove(pair.Key, out _);
    }
  }
}
