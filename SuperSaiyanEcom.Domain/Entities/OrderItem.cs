namespace SuperSaiyanEcom.Domain.Entities;

public class OrderItem: AuditableEntity
{
  private OrderItem() {}
  internal OrderItem(Guid productId, decimal unitPrice, int quantity, string productName)
  {
    this.ProductId = productId;
    this.UnitPrice = unitPrice;
    this.Quantity = quantity;
    this.ProductName = productName;
  }
  public Guid OrderId { get; set; }
  public Order Order { get; set; }
  public Guid ProductId { get; set; }
  public Product Product { get; set; }
  public decimal LineTotal => this.UnitPrice * this.Quantity;
  public string ProductName { get; set; }
  public int Quantity { get; set; }
  public decimal UnitPrice { get; set; }
}
