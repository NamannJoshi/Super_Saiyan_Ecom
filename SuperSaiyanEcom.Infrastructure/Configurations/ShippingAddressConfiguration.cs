using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class ShippingAddressConfiguration: IEntityTypeConfiguration<ShippingAddress>
{
  public void Configure(EntityTypeBuilder<ShippingAddress> builder)
  {
    builder.ToTable("shipping_addresses");
    builder.HasKey(a => a.Id);

    builder.Property(a => a.RecipientName).HasMaxLength(200);
    builder.Property(a => a.Phone).HasMaxLength(32);
    builder.Property(a => a.HouseNo).HasMaxLength(64);
    builder.Property(a => a.Street).HasMaxLength(256);
    builder.Property(a => a.City).HasMaxLength(128);
    builder.Property(a => a.State).HasMaxLength(128);
    builder.Property(a => a.PostalCode).HasMaxLength(16);
    builder.Property(a => a.Country).HasMaxLength(64);

    builder.HasIndex(a => new { a.UserId, a.IsActive });

    builder.HasOne(a => a.User)
      .WithMany()
      .HasForeignKey(a => a.UserId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
