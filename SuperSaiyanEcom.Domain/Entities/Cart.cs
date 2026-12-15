using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Domain.Entities;

public class Cart: AuditableEntity
{
  private readonly List<CartItem> cartItems = new();

  private Cart() {}
  public Cart(Guid userId)
  {
    this.UserId = userId;
    this.Status = CartStatus.Active;
  }

  public Guid UserId { get; private set; }
  public User User { get; private set; }
  public CartStatus Status { get; private set; } = CartStatus.Active;
  // Chosen at checkout, not at cart creation.
  public Guid? ShippingAddressId { get; private set; }
  public ShippingAddress? ShippingAddress { get; private set; }
  public IReadOnlyCollection<CartItem> CartItems => this.cartItems;
  // Derived: never persisted, so it cannot go stale.
  public decimal SubTotal => this.cartItems.Sum(ci => ci.LineTotal);

  // Stock/price/active checks against the product are the caller's (service's) job;
  // the cart validates only what it can know on its own.
  public void AddItem(Guid productId, decimal unitPrice, int availableStock, int quantity)
  {
    this.EnsureActive();
    ValidateQuantity(quantity);
    ValidatePrice(unitPrice);

    var existing = this.Find(productId);
    var newQuantity = (existing?.Quantity ?? 0) + quantity;
    ValidateStock(availableStock, newQuantity);

    if (existing != null)
      existing.Set(newQuantity, unitPrice);
    else
      this.cartItems.Add(new CartItem(productId, unitPrice, quantity));

    this.Touch();
  }

  // quantity == 0 removes the line.
  public void SetQuantity(Guid productId, decimal unitPrice, int availableStock, int quantity)
  {
    this.EnsureActive();
    var item = this.Find(productId)
        ?? throw new KeyNotFoundException("cart item is not found.");

    if (quantity == 0)
    {
      this.cartItems.Remove(item);
      this.Touch();
      return;
    }

    ValidateQuantity(quantity);
    ValidatePrice(unitPrice);
    ValidateStock(availableStock, quantity);

    item.Set(quantity, unitPrice);
    this.Touch();
  }

  public void RemoveItem(Guid productId)
  {
    this.EnsureActive();
    var item = this.Find(productId)
        ?? throw new KeyNotFoundException("cart item is not found.");

    this.cartItems.Remove(item);
    this.Touch();
  }

  public void ClearCart()
  {
    this.EnsureActive();

    this.cartItems.Clear();
    this.Touch();
  }

  public void SetShippingAddress(Guid shippingAddressId)
  {
    this.EnsureActive();
    this.ShippingAddressId = shippingAddressId;
    this.Touch();
  }

  public void SetInactive()
  {
    this.Status = CartStatus.Inactive;
    this.Touch();
  }

  private CartItem? Find(Guid productId) =>
    this.cartItems.FirstOrDefault(ci => ci.ProductId == productId);

  private static void ValidateQuantity(int quantity)
  {
    if (quantity <= 0)
      throw new ArgumentOutOfRangeException(nameof(quantity), "item with non-positive quantity is not accepted.");
  }

  private static void ValidatePrice(decimal unitPrice)
  {
    if (unitPrice < 0)
      throw new ArgumentOutOfRangeException(nameof(unitPrice), "price cannot be negative.");
  }

  private static void ValidateStock(int stock, int quantity)
  {
    if (quantity > stock)
      throw new InvalidOperationException("insufficient stocks present in the inventory");
  }

  private void EnsureActive()
  {
    if (this.Status != CartStatus.Active)
      throw new InvalidOperationException("operation on inactive cart is not allowed.");
  }
}
