using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Models;

public class CartDto
{
  public Guid UserId { get; set; }
  public CartStatus Status { get; set; }
  public Guid? ShippingAddressId { get; set; }
  // One page of lines. TotalCount on the page is the number of lines in the whole cart.
  public PagedResult<CartItemDto> CartItems { get; set; } = new([], 1, 1, 0);
  // Over the whole cart, not just this page.
  public decimal SubTotal { get; set; }
}

public class CartWriteDto
{
  public Guid ProductId { get; set; }
  public int Quantity { get; set; }
}
