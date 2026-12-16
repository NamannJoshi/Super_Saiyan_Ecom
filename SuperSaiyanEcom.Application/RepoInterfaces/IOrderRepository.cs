using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IOrderRepository
{
  IQueryable<Order> GetAll();
  IQueryable<Order> GetOrdersByUserId(Guid userId, OrderStatus? status);
  IReadOnlyCollection<Order> GetOrderByStatus(OrderStatus status);
  Task<Order?> GetById(Guid orderId);
  Task Create(Order entity);
  void Remove(Order entity);
  Task SaveChangesAsync();
}
