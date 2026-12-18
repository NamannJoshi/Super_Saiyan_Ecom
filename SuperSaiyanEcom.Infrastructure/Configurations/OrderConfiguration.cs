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
