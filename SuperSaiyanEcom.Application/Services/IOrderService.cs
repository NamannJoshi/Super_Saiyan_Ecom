using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Services;

public interface IOrderService
{
  IQueryable<Order> GetOrdersByUserId(Guid userId, OrderStatus? orderStatus = null);
  Task ConfirmOrder(Guid orderId);
  Task CancelOrder(Guid orderId);
  Task Checkout(Guid userId);
}
