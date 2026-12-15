using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class ProductConfiguration: IEntityTypeConfiguration<Product>
{
  public void Configure(EntityTypeBuilder<Product> builder)
  {
    builder.ToTable("products", table =>
    {
      table.HasCheckConstraint(
        "CX_Product_Stock_Non_Negative",
        "\"QuantityInStock\" >= 0"
      );
    });
    builder.HasKey(p => p.Id);

    builder.Property(p => p.Title).HasMaxLength(256);
    builder.Property(p => p.Description).HasMaxLength(1256);
    builder.Property(p => p.ImageUrls).HasMaxLength(6);

    builder.Property(p => p.Price).HasPrecision(8,2);

    builder.HasIndex(p => new { p.CategoryId, p.IsActive });
  }
}
