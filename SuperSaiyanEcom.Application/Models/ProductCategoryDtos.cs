using System.ComponentModel.DataAnnotations;

namespace SuperSaiyanEcom.Application.Models;

public class ProductCategoryWriteDto
{
  [Required, StringLength(156)]
  public string Name { get; set; } = string.Empty;

  public bool IsActive { get; set; }

  public string? ImageUrl { get; set; }

  public Guid? ParentCategoryId { get; set; }
}

public class ProductCategoryReadDto
{
  public Guid Id { get; set; }
  public string Name { get; set; } = string.Empty;
  public bool IsActive { get; set; }
  public string? ImageUrl { get; set; }
  public Guid? ParentCategoryId { get; set; }
  public DateTime CreatedAt { get; set; }
  public DateTime? UpdatedAt { get; set; }
}
