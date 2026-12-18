using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class ReservationRepository: Repository<Reservation>, IReservationRepository
{
  public ReservationRepository(AppDbContext context): base(context) {}

  public async Task<List<Product>> LockProducts(IEnumerable<Guid> productIds, CancellationToken cancellationToken = default)
  {
    var ids = productIds.Distinct().ToArray();

    return await this.context.Products
      .FromSql($"SELECT * FROM products WHERE \"Id\" = ANY({ids}) ORDER BY \"Id\" FOR UPDATE")
      .ToListAsync(cancellationToken);
  }

  public async Task<Dictionary<Guid, int>> GetActiveReservedQuantities(IEnumerable<Guid> productIds, DateTime utcNow, CancellationToken cancellationToken = default)
  {
    var ids = productIds.Distinct().ToList();

    return await this.dbSet
      .Where(r => ids.Contains(r.ProductId) && r.ExpiresAt > utcNow)
      .GroupBy(r => r.ProductId)
      .Select(g => new { ProductId = g.Key, Reserved = g.Sum(r => r.ReservedQuantity) })
      .ToDictionaryAsync(x => x.ProductId, x => x.Reserved, cancellationToken);
  }

  public async Task<List<Reservation>> GetByOrderItemIds(IEnumerable<Guid> orderItemIds, CancellationToken cancellationToken = default)
  {
    var ids = orderItemIds.ToList();
    return await this.dbSet.Where(r => ids.Contains(r.OrderItemId)).ToListAsync(cancellationToken);
  }

  public async Task<int> DeleteExpired(DateTime cutoff, int take, CancellationToken cancellationToken = default)
  {
    var ids = await this.dbSet
      .Where(r => r.ExpiresAt < cutoff)
      .OrderBy(r => r.ExpiresAt)
      .Select(r => r.Id)
      .Take(take)
      .ToListAsync(cancellationToken);

    if (ids.Count == 0) return 0;

    return await this.dbSet.Where(r => ids.Contains(r.Id)).ExecuteDeleteAsync(cancellationToken);
  }

  public async Task AddRange(IEnumerable<Reservation> reservations, CancellationToken cancellationToken = default)
  {
    await this.dbSet.AddRangeAsync(reservations, cancellationToken);
  }

  public void RemoveRange(IEnumerable<Reservation> reservations)
  {
    this.dbSet.RemoveRange(reservations);
  }
}
