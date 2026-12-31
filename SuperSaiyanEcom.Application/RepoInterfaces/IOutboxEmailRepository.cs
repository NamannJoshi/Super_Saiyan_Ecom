using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IOutboxEmailRepository
{
  /// <summary>Tracks the email; it is stored by the caller's next SaveChanges, in the caller's transaction.</summary>
  void Add(OutboxEmail email);

  /// <summary>
  /// Takes due, unsent emails (oldest first), counts the attempt and hides them until
  /// <paramref name="leaseUntil"/>, so parallel workers never take the same one. If the process dies
  /// mid-send they become due again after the lease.
  /// </summary>
  Task<List<OutboxEmail>> ClaimDue(DateTime utcNow, DateTime leaseUntil, int maxAttempts, int take, CancellationToken cancellationToken = default);

  Task MarkSent(Guid id, CancellationToken cancellationToken = default);
  Task MarkFailed(Guid id, string error, DateTime nextAttemptAt, CancellationToken cancellationToken = default);

  /// <returns>How many were deleted.</returns>
  Task<int> DeleteSentBefore(DateTime cutoff, CancellationToken cancellationToken = default);
}
