namespace SuperSaiyanEcom.Domain.Entities;

// A hold on `ReservedQuantity` units of a product for one order line.
// Available stock = Product.QuantityInStock - sum(active reservations).
// Deleted (and stock decremented) when the order is confirmed; ignored once ExpiresAt passes.
public class Reservation: AuditableEntity
{
  private Reservation() {}

  public Reservation(Guid orderItemId, Guid productId, int quantity, DateTime expiresAt)
  {
    if (quantity <= 0)
      throw new ArgumentOutOfRangeException(nameof(quantity), "reserved quantity must be positive.");

    this.OrderItemId = orderItemId;
    this.ProductId = productId;
    this.ReservedQuantity = quantity;
    this.ExpiresAt = expiresAt;
  }

  public Guid ProductId { get; private set; }
  public Guid OrderItemId { get; private set; }
  public int ReservedQuantity { get; private set; }
  public DateTime ExpiresAt { get; private set; }

  public bool IsActive(DateTime utcNow) => this.ExpiresAt > utcNow;
}
