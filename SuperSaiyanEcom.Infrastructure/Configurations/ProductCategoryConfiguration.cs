using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class ProductCategoryConfiguration: IEntityTypeConfiguration<ProductCategory>
{
  public void Configure(EntityTypeBuilder<ProductCategory> builder)
  {
    builder.ToTable("product_categories");
    builder.HasKey(pc => pc.Id);

    builder.Property(pc => pc.Name).HasMaxLength(156);

    builder.HasMany(pc => pc.Categories)
      .WithOne(p => p.ParentCategory)
      .HasForeignKey(p => p.ParentCategoryId)
      .OnDelete(DeleteBehavior.NoAction);
  }
}
