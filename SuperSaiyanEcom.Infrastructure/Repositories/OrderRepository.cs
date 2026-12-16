using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class OrderRepository: IOrderRepository
{
  private readonly AppDbContext context;
  private readonly DbSet<Order> dbSet;

  public OrderRepository(AppDbContext context)
  {
    this.context = context;
    this.dbSet = this.context.Set<Order>();
  }

  public IQueryable<Order> GetAll()
  {
    return this.dbSet;
  }

  public IQueryable<Order> GetOrdersByUserId(Guid userId, OrderStatus? status = null)
  {
    var query = this.dbSet
      .Include(o => o.OrderItems)
      .Where(
      o => o.UserId == userId
    );

    if (status != null)
    {
      query.Where(o => o.Status == status);
    }

    return query;
  }

  public async Task<Order?> GetById(Guid orderId)
  {
    return await this.dbSet
      .Where(o => o.Id == orderId)
      .Include(o => o.OrderItems)
      .FirstOrDefaultAsync();
  }

  public IReadOnlyCollection<Order> GetOrderByStatus(OrderStatus status)
  {
    return this.dbSet
    .AsNoTracking()
    .Where(o => o.Status == status).ToList();
  }

  public async Task Create(Order entity)
  {
    await this.dbSet.AddAsync(entity);
  }

  public void Remove(Order entity)
  {
    this.dbSet.Remove(entity);
  }

  public async Task SaveChangesAsync()
  {
    await this.context.SaveChangesAsync();
  }
}
