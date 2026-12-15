using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class CartConfiguration: IEntityTypeConfiguration<Cart>
{
  public void Configure(EntityTypeBuilder<Cart> builder)
  {
    builder.ToTable("carts");
    builder.HasKey(c => c.Id);

    builder.Ignore(c => c.SubTotal);

    builder.Property<uint>("xmin")
      .HasColumnType("xid")
      .ValueGeneratedOnAddOrUpdate()
      .IsConcurrencyToken();

    builder.Navigation(c => c.CartItems).UsePropertyAccessMode(PropertyAccessMode.Field);

    builder.HasIndex(c => new { c.UserId, c.Status });

    builder.HasOne(c => c.User)
      .WithMany()
      .HasForeignKey(c => c.UserId)
      .OnDelete(DeleteBehavior.Cascade);

    builder.HasOne(c => c.ShippingAddress)
      .WithMany()
      .HasForeignKey(c => c.ShippingAddressId)
      .OnDelete(DeleteBehavior.NoAction);

    builder.HasMany(c => c.CartItems)
      .WithOne(ci => ci.Cart)
      .HasForeignKey(ci => ci.CartId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
