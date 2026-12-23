namespace SuperSaiyanEcom.Application.Services;

public record ExpirySweepResult(int OrdersCancelled, int OrdersDeleted, int ReservationsReleased, int RefreshTokensDeleted, int PasswordResetTokensDeleted);

public interface IExpirySweeperService
{
  // Handles abandoned orders (Pending and ExpiresAt + orderGrace < utcNow) together with their
  // reservations: orders that never had a payment attempt are deleted; the rest are cancelled and
  // their unfinished payments failed. Then deletes any remaining expired reservations and expired
  // refresh tokens (expired ones are unusable whether or not they were revoked).
  // ExpiresAt is the only pivot; work is done in batches of `batchSize`, one transaction each.
  Task<ExpirySweepResult> Sweep(DateTime utcNow, TimeSpan orderGrace, int batchSize, CancellationToken cancellationToken = default);
}
