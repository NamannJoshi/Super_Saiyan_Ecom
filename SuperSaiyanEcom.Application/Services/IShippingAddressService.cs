using SuperSaiyanEcom.Application.Models;

namespace SuperSaiyanEcom.Application.Services;

// Every operation is scoped to `userId` (taken from the token). Someone else's address behaves as missing.
public interface IShippingAddressService
{
  Task<List<ShippingAddressReadDto>> GetMine(Guid userId, CancellationToken cancellationToken = default);
  Task<ShippingAddressReadDto> Create(Guid userId, ShippingAddressWriteDto payload, CancellationToken cancellationToken = default);
  Task Update(Guid userId, Guid addressId, ShippingAddressWriteDto payload, CancellationToken cancellationToken = default);
  Task Delete(Guid userId, Guid addressId, CancellationToken cancellationToken = default);
}
