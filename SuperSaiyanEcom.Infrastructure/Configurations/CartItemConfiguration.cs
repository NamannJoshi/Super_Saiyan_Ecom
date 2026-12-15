using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class CartItemConfiguration: IEntityTypeConfiguration<CartItem>
{
  public void Configure(EntityTypeBuilder<CartItem> builder)
  {
    builder.ToTable("cart_items", table =>
    {
      table.HasCheckConstraint("CX_CartItem_Quantity_Positive", "\"Quantity\" > 0");
    });
    builder.HasKey(ci => ci.Id);

    builder.Ignore(ci => ci.LineTotal);
    builder.Property(ci => ci.Price).HasPrecision(8, 2);

    builder.HasIndex(ci => new { ci.CartId, ci.ProductId }).IsUnique();

    builder.HasOne(ci => ci.Product)
      .WithMany()
      .HasForeignKey(ci => ci.ProductId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
