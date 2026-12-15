namespace SuperSaiyanEcom.Domain.Entities;

public class ProductCategory: AuditableEntity
{
  public ProductCategory() {}
  public ProductCategory(string name, bool isActive, string? imageUrl, Guid? parentCategoryId)
  {
    this.Name = name;
    this.IsActive = isActive;
    this.ImageUrl = imageUrl;
    this.ParentCategoryId = parentCategoryId;
  }
  public string Name { get; set; }
  public bool IsActive  { get; set; }
  public string? ImageUrl { get; set; }
  public Guid? ParentCategoryId { get; set; }
  public ProductCategory? ParentCategory { get; set; }
  public ICollection<ProductCategory> Categories { get; set; } = new List<ProductCategory>();
  public ICollection<Product> Products { get; set; } = new List<Product>();
}
