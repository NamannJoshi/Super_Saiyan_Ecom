using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Models;

public class OrderDto
{
  public Guid Id { get; set; }
  public string OrderNumber { get; set; }
  public OrderStatus Status { get; set; }
  public decimal TotalPrice { get; set; }
  public DateTime CreatedAt { get; set; }
  // A Pending order must be paid before this, or its stock reservation lapses.
  public DateTime ExpiresAt { get; set; }
  // Null only for orders placed before addresses were captured.
  public ShippingInfoDto? ShipTo { get; set; }
  public IReadOnlyCollection<OrderItemDto> OrderItems { get; set; }
}

public class OrderItemDto
{
  public Guid ProductId { get; set; }
  public string ProductName { get; set; }
  public int Quantity { get; set; }
  public decimal UnitPrice { get; set; }
  public decimal LineTotal { get; set; }
}
