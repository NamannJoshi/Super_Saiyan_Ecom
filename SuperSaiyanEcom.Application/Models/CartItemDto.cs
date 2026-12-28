namespace SuperSaiyanEcom.Application.Models;

public class CartItemDto
{
  public Guid ProductId { get; set; }
  // Display fields, so a cart can render without a lookup per line.
  public string ProductTitle { get; set; } = string.Empty;
  public string? ImageUrl { get; set; }
  public int Quantity { get; set; }
  public decimal Price { get; set; }
  public decimal LineTotal { get; set; }
}
