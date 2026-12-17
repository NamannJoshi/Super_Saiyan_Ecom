namespace SuperSaiyanEcom.Domain.Entities;

public class Product: AuditableEntity
{
  public Product() {}
  public Product(string title, string? description, int stock)
  {
    this.Title = title;
    this.Description = description;
    this.QuantityInStock = stock;
  }
  public string Title { get; set; }
  public string? Description { get; set; }
  public decimal Price { get; set; }
  public bool IsActive { get; set; } = false;
  public int QuantityInStock { get; set; }
  public Guid CategoryId { get; set; }
  public ProductCategory Category { get; set; }
  public ICollection<string> ImageUrls { get; set; } = new List<string>();
  public ICollection<Review> Reviews { get; set; } = new List<Review>();
  
  public void DeductStock(int quantity)
  {
    if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
    if (quantity > this.QuantityInStock)
      throw new InvalidOperationException($"insufficient stock for product {this.Title}.");

    this.QuantityInStock -= quantity;
    this.Touch();
  }

  public void UpdateStock(int stock)
  {
    if (stock < 0) throw new ArgumentException("Product quantity cannot have negative value");

    this.QuantityInStock = stock;
    this.Touch();
  }
}
