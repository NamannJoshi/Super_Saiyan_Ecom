using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class ProductConfiguration: IEntityTypeConfiguration<Product>
{
  public void Configure(EntityTypeBuilder<Product> builder)
  {
    builder.ToTable("products");
    builder.HasKey(p => p.Id);

    builder.Property(p => p.Title).HasMaxLength(256);
    builder.Property(p => p.Description).HasMaxLength(1256);
  }
}
