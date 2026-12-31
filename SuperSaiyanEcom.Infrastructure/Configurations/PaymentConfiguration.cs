using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class PaymentConfiguration: IEntityTypeConfiguration<Payment>
{
  public void Configure(EntityTypeBuilder<Payment> builder)
  {
    builder.ToTable("payments", table =>
    {
      table.HasCheckConstraint("CX_Payment_Amount_Non_Negative", "\"Amount\" >= 0");
    });
    builder.HasKey(p => p.Id);

    builder.Property(p => p.Amount).HasPrecision(10, 2);
    builder.Property(p => p.PaymentMethod).HasMaxLength(64);
    builder.Property(p => p.PaymentProviderId).HasMaxLength(256);
    builder.Property(p => p.CheckoutSessionId).HasMaxLength(256);

    builder.HasIndex(p => p.OrderId);
    builder.HasIndex(p => p.PaymentProviderId);
    builder.HasIndex(p => p.PaymentEventId).IsUnique();
    builder.HasIndex(p => p.CheckoutSessionId).IsUnique();
  }
}
