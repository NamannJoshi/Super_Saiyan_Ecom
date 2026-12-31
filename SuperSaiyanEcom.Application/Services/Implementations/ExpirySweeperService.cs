using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class ExpirySweeperService: IExpirySweeperService
{
  private readonly IOrderRepository orderRepository;
  private readonly IReservationRepository reservationRepository;
  private readonly IRefreshTokenRepository refreshTokenRepository;
  private readonly IPasswordResetTokenRepository passwordResetTokenRepository;
  private readonly IUnitOfWork unitOfWork;
  private readonly IOrderNotifier notifier;

  public ExpirySweeperService(
    IOrderRepository orderRepository,
    IReservationRepository reservationRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IPasswordResetTokenRepository passwordResetTokenRepository,
    IUnitOfWork unitOfWork,
    IOrderNotifier notifier)
  {
    this.passwordResetTokenRepository = passwordResetTokenRepository;
    this.orderRepository = orderRepository;
    this.reservationRepository = reservationRepository;
    this.refreshTokenRepository = refreshTokenRepository;
    this.unitOfWork = unitOfWork;
    this.notifier = notifier;
  }

  public async Task<ExpirySweepResult> Sweep(DateTime utcNow, TimeSpan orderGrace, int batchSize, CancellationToken cancellationToken = default)
  {
    var (cancelled, deleted) = await this.CancelAbandonedOrders(utcNow - orderGrace, batchSize, cancellationToken);
    var released = await this.DeleteExpiredReservations(utcNow, batchSize, cancellationToken);

    var refreshTokens = await this.DeleteExpiredRefreshTokens(utcNow, batchSize, cancellationToken);

    var resetTokens = await this.DeleteExpiredPasswordResetTokens(utcNow, batchSize, cancellationToken);

    return new ExpirySweepResult(cancelled, deleted, released, refreshTokens, resetTokens);
  }

  private async Task<int> DeleteExpiredPasswordResetTokens(DateTime cutoff, int batchSize, CancellationToken cancellationToken)
  {
    var total = 0;
    int batch;

    do
    {
      batch = await this.passwordResetTokenRepository.DeleteExpired(cutoff, batchSize, cancellationToken);
      total += batch;
    } while (batch == batchSize && !cancellationToken.IsCancellationRequested);

    return total;
  }

  private async Task<int> DeleteExpiredRefreshTokens(DateTime cutoff, int batchSize, CancellationToken cancellationToken)
  {
    var total = 0;
    int batch;

    do
    {
      batch = await this.refreshTokenRepository.DeleteExpired(cutoff, batchSize, cancellationToken);
      total += batch;
    } while (batch == batchSize && !cancellationToken.IsCancellationRequested);

    return total;
  }

  private async Task<(int Cancelled, int Deleted)> CancelAbandonedOrders(DateTime cutoff, int batchSize, CancellationToken cancellationToken)
  {
    var totalCancelled = 0;
    var totalDeleted = 0;
    int batch;
    int batchDeleted;

    do
    {
      batch = 0;
      batchDeleted = 0;
      await this.unitOfWork.ExecuteInTransaction(async () =>
      {
        var orders = await this.orderRepository.ClaimExpiredPending(cutoff, batchSize, cancellationToken);
        if (orders.Count == 0) return;

        var itemIds = orders.SelectMany(o => o.OrderItems).Select(oi => oi.Id);
        var reservations = await this.reservationRepository.GetByOrderItemIds(itemIds, cancellationToken);
        this.reservationRepository.RemoveRange(reservations);

        var deleted = 0;
        foreach (var order in orders)
        {
          if (order.Payments.Count == 0)
          {
            // Checkout was clicked but no payment was ever attempted: nothing to audit, drop it
            // (order items cascade).
            this.orderRepository.Remove(order);
            deleted++;
            continue;
          }

          // A payment was attempted: keep the order as Cancelled so a late Stripe webhook
          // can still be reconciled or refunded.
          order.Status = OrderStatus.Cancelled;
          this.notifier.StatusChanged(order, paymentExpired: true);

          foreach (var payment in order.Payments.Where(p => p.Status == PaymentStatus.Pending))
          {
            payment.Status = PaymentStatus.Failed;
          }
        }

        await this.orderRepository.SaveChangesAsync();
        batch = orders.Count;
        batchDeleted = deleted;
      }, cancellationToken);

      totalDeleted += batchDeleted;
      totalCancelled += batch - batchDeleted;
    } while (batch == batchSize && !cancellationToken.IsCancellationRequested);

    return (totalCancelled, totalDeleted);
  }

  private async Task<int> DeleteExpiredReservations(DateTime cutoff, int batchSize, CancellationToken cancellationToken)
  {
    var total = 0;
    int batch;

    do
    {
      batch = await this.reservationRepository.DeleteExpired(cutoff, batchSize, cancellationToken);
      total += batch;
    } while (batch == batchSize && !cancellationToken.IsCancellationRequested);

    return total;
  }
}
