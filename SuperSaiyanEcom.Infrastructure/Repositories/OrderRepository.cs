using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.Models;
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

  public async Task<PagedResult<Order>> GetOrdersPage(Guid? userId, OrderStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
  {
    var query = this.dbSet.AsNoTracking();

    if (userId != null)
    {
      query = query.Where(o => o.UserId == userId);
    }

    if (status != null)
    {
      query = query.Where(o => o.Status == status);
    }

    var total = await query.CountAsync(cancellationToken);

    var items = await query
      .OrderByDescending(o => o.CreatedAt).ThenBy(o => o.Id)
      .Skip((page - 1) * pageSize)
      .Take(pageSize)
      .Include(o => o.OrderItems)
      .AsSplitQuery()
      .ToListAsync(cancellationToken);

    return new PagedResult<Order>(items, page, pageSize, total);
  }

  public async Task<Order?> GetById(Guid orderId)
  {
    return await this.dbSet
      .Where(o => o.Id == orderId)
      .Include(o => o.OrderItems)
      .Include(o => o.User)
      .FirstOrDefaultAsync();
  }

  public async Task<List<Order>> ClaimExpiredPending(DateTime cutoff, int take, CancellationToken cancellationToken = default)
  {
    var pending = (int)OrderStatus.Pending;

    var ids = await this.context.Database
      .SqlQuery<Guid>($"SELECT \"Id\" AS \"Value\" FROM orders WHERE \"Status\" = {pending} AND \"ExpiresAt\" < {cutoff} ORDER BY \"ExpiresAt\" LIMIT {take} FOR UPDATE SKIP LOCKED")
      .ToListAsync(cancellationToken);

    if (ids.Count == 0) return new List<Order>();

    return await this.dbSet
      .Where(o => ids.Contains(o.Id))
      .Include(o => o.OrderItems)
      .Include(o => o.Payments)
      .Include(o => o.User)
      .AsSplitQuery()
      .ToListAsync(cancellationToken);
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
