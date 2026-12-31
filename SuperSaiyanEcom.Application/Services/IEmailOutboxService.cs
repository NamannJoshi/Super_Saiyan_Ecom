namespace SuperSaiyanEcom.Application.Services;

public interface IEmailOutboxService
{
  /// <summary>Sends one batch of due emails. A failed one is rescheduled with a growing delay.</summary>
  /// <returns>How many were attempted; 0 means nothing is due.</returns>
  Task<int> SendDue(int batchSize, int maxAttempts, CancellationToken cancellationToken = default);

  /// <returns>How many were deleted.</returns>
  Task<int> DeleteSentBefore(DateTime cutoff, CancellationToken cancellationToken = default);
}
