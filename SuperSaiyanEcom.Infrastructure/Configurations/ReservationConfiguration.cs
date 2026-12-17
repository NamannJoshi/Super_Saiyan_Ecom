using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class ReservationConfiguration: IEntityTypeConfiguration<Reservation>
{
  public void Configure(EntityTypeBuilder<Reservation> builder)
  {
    builder.ToTable("reservations", table =>
    {
      table.HasCheckConstraint("CX_Reservation_Quantity_Positive", "\"ReservedQuantity\" > 0");
    });

    builder.HasKey(r => r.Id);

    // One hold per order line.
    builder.HasIndex(r => r.OrderItemId).IsUnique();
    // Availability query: active reservations per product.
    builder.HasIndex(r => new { r.ProductId, r.ExpiresAt });

    builder.HasOne<OrderItem>()
      .WithMany()
      .HasForeignKey(r => r.OrderItemId)
      .OnDelete(DeleteBehavior.Cascade);

    builder.HasOne<Product>()
      .WithMany()
      .HasForeignKey(r => r.ProductId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
