using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
  public void Configure(EntityTypeBuilder<RefreshToken> builder)
  {
    builder.ToTable("refresh_tokens");
    builder.HasKey(t => t.Id);

    // SHA-256 as base64 is 44 chars.
    builder.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();

    builder.HasIndex(t => t.TokenHash).IsUnique();
    builder.HasIndex(t => t.FamilyId);
    builder.HasIndex(t => t.UserId);

    builder.HasOne<User>()
      .WithMany()
      .HasForeignKey(t => t.UserId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
