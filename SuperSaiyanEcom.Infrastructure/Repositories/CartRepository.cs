using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class CartRepository : Repository<Cart>, ICartRepository
{
  public CartRepository(AppDbContext context) : base(context) { }

  public Task<Cart?> GetActiveByUserId(Guid userId, CancellationToken cancellationToken = default)
  {
    return this.dbSet
      .Include(c => c.CartItems)
        .ThenInclude(ci => ci.Product)
      .FirstOrDefaultAsync(c => c.UserId == userId && c.Status == CartStatus.Active, cancellationToken);
  }
}
