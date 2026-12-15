using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class ReviewConfiguration: IEntityTypeConfiguration<Review>
{
  public void Configure(EntityTypeBuilder<Review> builder)
  {
    builder.ToTable("reviews");
    builder.HasKey(r => r.Id);

    builder.Property(r => r.CommentBody).HasMaxLength(1256);

    builder.HasIndex(r => new { r.ProductId, r.CreatedAt });

    builder.HasOne(r => r.User)
      .WithMany()
      .HasForeignKey(r => r.UserId)
      .OnDelete(DeleteBehavior.NoAction);

    builder.HasOne(r => r.Product)
      .WithMany(p => p.Reviews)
      .HasForeignKey(r => r.ProductId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
