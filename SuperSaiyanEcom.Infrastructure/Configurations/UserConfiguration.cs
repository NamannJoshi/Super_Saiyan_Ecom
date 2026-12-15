using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class UserConfiguration: IEntityTypeConfiguration<User>
{
  public void Configure(EntityTypeBuilder<User> builder)
  {
    builder.ToTable("users");
    builder.HasKey(u => u.Id);

    builder.Property(u => u.Username).HasMaxLength(512);
    builder.Property(u => u.Email).HasMaxLength(512);
    builder.Property(u => u.HashedPassword).HasMaxLength(512);

    builder.HasIndex(u => u.Email).IsUnique();
  }
}
