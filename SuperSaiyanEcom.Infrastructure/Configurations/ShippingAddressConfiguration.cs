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

    builder.HasIndex(a => new { a.UserId, a.IsActive });

    builder.HasOne(a => a.User)
      .WithMany()
      .HasForeignKey(a => a.UserId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
