using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Services;

public interface IOrderService
{
  Task<PagedResult<OrderDto>> GetOrdersByUserId(Guid userId, OrderStatus? orderStatus, PageRequest paging, CancellationToken cancellationToken = default);
  Task ConfirmOrder(Guid orderId);
  Task CancelOrder(Guid orderId);
  Task Checkout(Guid userId);
}
