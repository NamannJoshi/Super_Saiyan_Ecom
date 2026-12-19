using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IShippingAddressRepository: IRepository<ShippingAddress>
{
  // The address only if it belongs to `userId`; null for a missing or someone else's address.
  Task<ShippingAddress?> GetOwned(Guid addressId, Guid userId, CancellationToken cancellationToken = default);
  Task<List<ShippingAddress>> GetByUser(Guid userId, CancellationToken cancellationToken = default);
  void Remove(ShippingAddress address);
}
