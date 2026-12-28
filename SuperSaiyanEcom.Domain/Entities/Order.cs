using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Domain.Entities;

public class Order: AuditableEntity
{
  public Order() {}
  public Order(Guid userId, IReadOnlyCollection<CartItem> cartItems, ShippingAddress shippingAddress)
  {
    this.UserId = userId;
    this.OrderNumber = NewOrderNumber();
    this.ShipTo = ShippingInfo.From(shippingAddress);
    this.Status = OrderStatus.Pending;
    this.ExpiresAt = DateTime.UtcNow.AddMinutes(30);

    foreach (var item in cartItems)
    {
      this.AddItem(item.ProductId, item.Price, item.Quantity, item.Product.Title);
    }

    this.TotalPrice = this.OrderItems.Sum(oi => oi.UnitPrice * oi.Quantity);
  }

  public string OrderNumber { get; set; }
  public Guid UserId { get; set; }
  public User User { get; set; }
  public OrderStatus Status { get; set; }
  // Delivery address as it was at checkout. Null only for orders created before this existed.
  // A copy, not a link: later edits or deletion of the user's saved address don't affect the order.
  public ShippingInfo? ShipTo { get; set; }
  public decimal TotalPrice { get; set; }
  public DateTime ExpiresAt { get; set; }
  public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
  public ICollection<Payment> Payments { get; set; } = new List<Payment>();

  public void AddItem(Guid productId, decimal unitPrice, int quantity, string productName)
  {
    this.ValidateQuantity(quantity);
    var item = new OrderItem(productId, unitPrice, quantity, productName);

    this.OrderItems.Add(item);
  }

  public Payment AddPayment(string paymentMethod)
  {
    var payment = new Payment("Stripe", this.TotalPrice);
    this.Payments.Add(payment);
    return payment;
  }

  // Human-facing reference, e.g. ORD-20261228-9F3A61C2. The date keeps it readable; 32 random bits
  // keep collisions negligible (the unique index is the backstop).
  private static string NewOrderNumber() =>
    $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(4))}";

  private void ValidateQuantity(int quantity)
  {
    if (quantity <= 0)
      throw new ArgumentOutOfRangeException("non-positive quantity is not acceptable.");
  }
}
