using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Services;

public interface IOrderService
{
  Task<PagedResult<OrderDto>> GetOrdersByUserId(Guid userId, OrderStatus? orderStatus, PageRequest paging, CancellationToken cancellationToken = default);
  // Admin listing: every user's orders.
  Task<PagedResult<OrderDto>> GetAllOrders(OrderStatus? orderStatus, PageRequest paging, CancellationToken cancellationToken = default);
  // Owner or admin only; anyone else gets NotFoundException so order ids can't be probed.
  Task<OrderDto> GetOrder(Guid orderId, Guid requesterId, bool isAdmin);
  Task ConfirmOrder(Guid orderId);
  // Owner or admin only; anyone else gets NotFoundException so order ids can't be probed.
  Task CancelOrder(Guid orderId, Guid requesterId, bool isAdmin);
  // Admin: moves a paid order forward (Processing -> Shipping -> Delivered).
  Task UpdateOrderStatus(Guid orderId, OrderStatus status);
  // Admin: removes a Pending or Cancelled order (nothing paid or deducted). Others conflict.
  Task DeleteOrder(Guid orderId);
  // Needs a shipping address: the given id, else the one chosen on the cart. It must belong to the
  // caller (NotFoundException otherwise) and is copied onto the order as a snapshot.
  // Returns the new Pending order, whose id the client passes to payment initialisation.
  Task<OrderDto> Checkout(Guid userId, Guid? shippingAddressId);
}
