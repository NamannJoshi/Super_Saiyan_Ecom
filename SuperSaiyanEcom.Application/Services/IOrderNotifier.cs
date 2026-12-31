using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services;

public interface IOrderNotifier
{
  /// <summary>
  /// Queues the customer email for the order's current status. Call after setting the status and before
  /// SaveChanges, so both are stored together. Needs order.User and order.OrderItems loaded.
  /// </summary>
  /// <param name="paymentExpired">For Cancelled: the system cancelled it because payment never completed.</param>
  void StatusChanged(Order order, bool paymentExpired = false);
}
