using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Models;

public class CartDto
{
  public Guid UserId { get; private set; }
  public CartStatus Status { get; private set; }
  public Guid? ShippingAddressId { get; private set; }
  public IReadOnlyCollection<CartItemDto> CartItems { get; set; }
  public decimal SubTotal { get; set; }
}

public class CartWriteDto
{
  public Guid ProductId { get; set; }
  public int Quantity { get; set; }
}
