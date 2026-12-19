using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class ShippingAddressRepository: Repository<ShippingAddress>, IShippingAddressRepository
{
  public ShippingAddressRepository(AppDbContext context): base(context) {}

  public Task<ShippingAddress?> GetOwned(Guid addressId, Guid userId, CancellationToken cancellationToken = default)
  {
    return this.dbSet.FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId, cancellationToken);
  }

  public Task<List<ShippingAddress>> GetByUser(Guid userId, CancellationToken cancellationToken = default)
  {
    return this.dbSet
      .AsNoTracking()
      .Where(a => a.UserId == userId)
      .OrderByDescending(a => a.CreatedAt)
      .ToListAsync(cancellationToken);
  }

  public void Remove(ShippingAddress address)
  {
    this.dbSet.Remove(address);
  }
}
