namespace SuperSaiyanEcom.Application.Services;

/// <summary>
/// Counts failed logins per email so one account can't be brute-forced from many IPs.
/// In-memory: correct for a single instance; use a shared store if the API is scaled out.
/// </summary>
public interface ILoginAttemptTracker
{
  /// <summary>How long the email stays locked out, or null when it may try.</summary>
  TimeSpan? GetLockout(string normalizedEmail);

  void RecordFailure(string normalizedEmail);

  /// <summary>Called after a successful login.</summary>
  void Reset(string normalizedEmail);
}
