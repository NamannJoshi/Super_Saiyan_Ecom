using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IPaymentRepository: IRepository<Payment>
{
  Task<Payment?> GetById(Guid paymentId, CancellationToken cancellationToken);
  // The order paid for through this Stripe Checkout Session, or null unless it is the user's own.
  Task<Guid?> GetOwnedOrderIdByCheckoutSessionId(string checkoutSessionId, Guid userId, CancellationToken cancellationToken);
  Task<bool> GetDuplicateEventByEventId(string eventId);
}
