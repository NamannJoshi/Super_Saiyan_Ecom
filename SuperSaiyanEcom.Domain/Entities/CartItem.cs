namespace SuperSaiyanEcom.Domain.Entities;

public class CartItem: AuditableEntity
{
  private CartItem() {}

  // Created only by Cart, which owns all invariants.
  internal CartItem(Guid productId, decimal unitPrice, int quantity)
  {
    this.ProductId = productId;
    this.Price = unitPrice;
    this.Quantity = quantity;
  }

  public Guid CartId { get; private set; }
  public Cart Cart { get; private set; }
  public Guid ProductId { get; private set; }
  public Product Product { get; private set; }
  public int Quantity { get; private set; }
  // Unit price as of the last add/update; refreshed by Cart, re-validated at checkout.
  public decimal Price { get; private set; }
  // Derived: never persisted, so it cannot go stale.
  public decimal LineTotal => this.Price * this.Quantity;

  internal void Set(int quantity, decimal unitPrice)
  {
    this.Quantity = quantity;
    this.Price = unitPrice;
    this.Touch();
  }
}
