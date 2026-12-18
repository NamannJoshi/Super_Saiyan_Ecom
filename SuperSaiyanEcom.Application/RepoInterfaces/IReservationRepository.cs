using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IReservationRepository: IRepository<Reservation>
{
  // Row-locks the products (SELECT ... FOR UPDATE, ordered by Id to avoid deadlocks).
  // Must be called inside a transaction; the locks last until it ends.
  Task<List<Product>> LockProducts(IEnumerable<Guid> productIds, CancellationToken cancellationToken = default);

  // Sum of non-expired reservations per product.
  Task<Dictionary<Guid, int>> GetActiveReservedQuantities(IEnumerable<Guid> productIds, DateTime utcNow, CancellationToken cancellationToken = default);

  Task<List<Reservation>> GetByOrderItemIds(IEnumerable<Guid> orderItemIds, CancellationToken cancellationToken = default);

  // Deletes up to `take` reservations whose ExpiresAt is before `cutoff`. Returns the number removed.
  Task<int> DeleteExpired(DateTime cutoff, int take, CancellationToken cancellationToken = default);

  Task AddRange(IEnumerable<Reservation> reservations, CancellationToken cancellationToken = default);
  void RemoveRange(IEnumerable<Reservation> reservations);
}
