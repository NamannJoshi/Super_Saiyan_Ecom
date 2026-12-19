using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class OrderConfiguration: IEntityTypeConfiguration<Order>
{
  public void Configure(EntityTypeBuilder<Order> builder)
  {
    builder.ToTable("orders", table =>
    {
      table.HasCheckConstraint("CX_Order_TotalPrice_Non_Negative", "\"TotalPrice\" >= 0");
    });
    builder.HasKey(o => o.Id);

    builder.Property(o => o.OrderNumber).HasMaxLength(64);
    builder.Property(o => o.TotalPrice).HasPrecision(10, 2);

    builder.HasIndex(o => o.OrderNumber).IsUnique();
    builder.HasIndex(o => new { o.UserId, o.Status });
    // "My orders" list: newest first per user.
    builder.HasIndex(o => new { o.UserId, o.CreatedAt }).IsDescending(false, true);

    builder.HasOne(o => o.User)
      .WithMany()
      .HasForeignKey(o => o.UserId)
      .OnDelete(DeleteBehavior.Restrict);

    // Optional owned snapshot: columns are nullable so pre-existing orders stay valid.
    builder.OwnsOne(o => o.ShipTo, s =>
    {
      s.Property(x => x.RecipientName).HasMaxLength(200);
      s.Property(x => x.Phone).HasMaxLength(32);
      s.Property(x => x.HouseNo).HasMaxLength(64);
      s.Property(x => x.Street).HasMaxLength(256);
      s.Property(x => x.City).HasMaxLength(128);
      s.Property(x => x.State).HasMaxLength(128);
      s.Property(x => x.PostalCode).HasMaxLength(16);
      s.Property(x => x.Country).HasMaxLength(64);
    });

    builder.HasMany(o => o.OrderItems)
      .WithOne(oi => oi.Order)
      .HasForeignKey(oi => oi.OrderId)
      .OnDelete(DeleteBehavior.Cascade);

    builder.HasMany(o => o.Payments)
      .WithOne(p => p.Order)
      .HasForeignKey(p => p.OrderId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
