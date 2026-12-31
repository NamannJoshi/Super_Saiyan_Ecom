using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IOrderRepository
{
  IQueryable<Order> GetAll();
  // Untracked, newest first, with OrderItems. Pages orders, not item rows.
  // userId == null returns every user's orders (admin listing).
  Task<PagedResult<Order>> GetOrdersPage(Guid? userId, OrderStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
  IReadOnlyCollection<Order> GetOrderByStatus(OrderStatus status);
  // Tracked, with OrderItems and User.
  Task<Order?> GetById(Guid orderId);
  // Pending orders whose ExpiresAt is before `cutoff`, with OrderItems, Payments and User (tracked).
  // Row-locks them (FOR UPDATE SKIP LOCKED), so concurrent sweepers never pick the same order.
  // Must be called inside a transaction.
  Task<List<Order>> ClaimExpiredPending(DateTime cutoff, int take, CancellationToken cancellationToken = default);
  Task Create(Order entity);
  void Remove(Order entity);
  Task SaveChangesAsync();
}
