using SuperSaiyanEcom.Application.Models;

namespace SuperSaiyanEcom.Application.Services;

public interface ICartService
{
  Task AddItem(Guid userId, CartWriteDto payload, CancellationToken cancellationToken = default);
  Task SetQuantity(Guid userId, CartWriteDto payload, CancellationToken cancellationToken = default);
  Task RemoveItem(Guid userId, Guid productId, CancellationToken cancellationToken = default);
  Task ClearCart(Guid userId, CancellationToken cancellationToken = default);
  Task<CartDto> GetActiveCartByUserId(Guid userId, CancellationToken cancellationToken);
}
