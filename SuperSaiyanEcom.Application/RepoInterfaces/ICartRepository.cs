using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface ICartRepository : IRepository<Cart>
{
  // Tracked, with CartItems loaded, so domain mutations persist on a single SaveChangesAsync.
  Task<Cart?> GetActiveByUserId(Guid userId, CancellationToken cancellationToken = default);
}
