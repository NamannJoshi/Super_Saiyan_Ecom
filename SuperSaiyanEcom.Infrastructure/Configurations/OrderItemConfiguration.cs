using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class OrderItemConfiguration: IEntityTypeConfiguration<OrderItem>
{
  public void Configure(EntityTypeBuilder<OrderItem> builder)
  {
    builder.ToTable("order_items", table =>
    {
      table.HasCheckConstraint("CX_OrderItem_Quantity_Non_Negative",
      "\"Quantity\" > 0");
      table.HasCheckConstraint("CX_UnitPrice_Non_Negative",
      "\"UnitPrice\" >= 0");
    });
    builder.HasKey(oi => oi.Id);

    builder.Ignore(oi => oi.LineTotal);
    builder.Property(oi => oi.UnitPrice).HasPrecision(8,2);
    
    builder.HasIndex(oi => new {oi.OrderId, oi.ProductId}).IsUnique();

    builder.HasOne(oi => oi.Order)
      .WithMany(o => o.OrderItems)
      .HasForeignKey(oi => oi.OrderId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
