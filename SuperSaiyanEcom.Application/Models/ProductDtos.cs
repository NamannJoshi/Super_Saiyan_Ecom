using System.ComponentModel.DataAnnotations;

namespace SuperSaiyanEcom.Application.Models;

public class ProductWriteDto
{
  [Required, StringLength(256)]
  public string Title { get; set; } = string.Empty;

  [StringLength(1256)]
  public string? Description { get; set; }

  [Range(typeof(decimal), "0", "79228162514264337593543950335")]
  public decimal Price { get; set; }

  public bool IsActive { get; set; }

  [Range(0, int.MaxValue)]
  public int QuantityInStock { get; set; }

  [Required]
  public Guid CategoryId { get; set; }

  public List<string> ImageUrls { get; set; } = new();
}

public class UploadSignatureDto
{
  public string CloudName { get; set; } = string.Empty;
  public string ApiKey { get; set; } = string.Empty;
  public long Timestamp { get; set; }
  public string Folder { get; set; } = string.Empty;
  public string AllowedFormats { get; set; } = string.Empty;
  public int MaxBytes { get; set; }
  public string Signature { get; set; } = string.Empty;
}

public class ProductReadDto
{
  public Guid Id { get; set; }
  public string Title { get; set; } = string.Empty;
  public string? Description { get; set; }
  public decimal Price { get; set; }
  public bool IsActive { get; set; }
  public int QuantityInStock { get; set; }
  public Guid CategoryId { get; set; }
  public string? CategoryName { get; set; }
  public List<string> ImageUrls { get; set; } = new();
  public DateTime CreatedAt { get; set; }
  public DateTime? UpdatedAt { get; set; }
}

// Single-product view: the product plus recommendations. Both lists hold active, in-stock products only, best first.
public class ProductDetailDto : ProductReadDto
{
  // Closest by embedding, favouring the same category; topped up with the category's newest products.
  public List<ProductReadDto> SimilarProducts { get; set; } = new();
  // Most often in the same paid order.
  public List<ProductReadDto> FrequentlyBoughtTogether { get; set; } = new();
}
