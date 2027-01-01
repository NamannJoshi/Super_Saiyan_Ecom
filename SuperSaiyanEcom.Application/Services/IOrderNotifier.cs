using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services;

public interface IOrderNotifier
{
  /// <summary>
  /// Queues the customer email and the live update for the order's current status. Call after setting the
  /// status and before SaveChanges: the email is stored with it, the live update goes out on commit. Needs order.User and order.OrderItems loaded.
  /// </summary>
  /// <param name="paymentExpired">For Cancelled: the system cancelled it because payment never completed.</param>
  void StatusChanged(Order order, bool paymentExpired = false);

  /// <summary>
  /// Tells every admin (email and live alert) that a payment succeeded for an order that can't be confirmed,
  /// so the customer was charged and someone must refund or review it. Call before SaveChanges.
  /// </summary>
  Task PaymentNeedsReview(Order order);
}
