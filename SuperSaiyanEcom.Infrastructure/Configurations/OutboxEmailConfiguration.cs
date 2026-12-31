using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class OutboxEmailConfiguration : IEntityTypeConfiguration<OutboxEmail>
{
  public void Configure(EntityTypeBuilder<OutboxEmail> builder)
  {
    builder.ToTable("outbox_emails");
    builder.HasKey(e => e.Id);

    builder.Property(e => e.ToAddress).HasMaxLength(320);
    builder.Property(e => e.Subject).HasMaxLength(256);
    builder.Property(e => e.LastError).HasMaxLength(OutboxEmailLimits.LastError);

    // The worker polls for unsent mail; sent rows stay out of the index.
    builder.HasIndex(e => e.NextAttemptAt).HasFilter("\"SentAt\" IS NULL");
  }
}

internal static class OutboxEmailLimits
{
  public const int LastError = 1000;
}
