using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NpgsqlTypes;
using Pgvector;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Configurations;

public class ProductConfiguration: IEntityTypeConfiguration<Product>
{
  public void Configure(EntityTypeBuilder<Product> builder)
  {
    builder.ToTable("products", table =>
    {
      table.HasCheckConstraint(
        "CX_Product_Stock_Non_Negative",
        "\"QuantityInStock\" >= 0"
      );
    });
    builder.HasKey(p => p.Id);

    builder.Property(p => p.Title).HasMaxLength(256);
    builder.Property(p => p.Description).HasMaxLength(1256);
    builder.Property(p => p.ImageUrls).HasMaxLength(6);

    builder.Property(p => p.Price).HasPrecision(8,2);

    builder.HasIndex(p => new { p.CategoryId, p.IsActive });

    // Catalogue browse (newest first): keyset on (CreatedAt, Id) over active products.
    builder.HasIndex(p => new { p.CreatedAt, p.Id })
      .IsDescending()
      .HasFilter("\"IsActive\" = true");

    // Full-text search. Shadow property: keeps Npgsql types out of the Domain project.
    builder.Property<NpgsqlTsVector>("SearchVector")
      .HasColumnType("tsvector")
      .HasComputedColumnSql(
        "to_tsvector('english', coalesce(\"Title\", '') || ' ' || coalesce(\"Description\", ''))",
        stored: true);
    builder.HasIndex("SearchVector").HasMethod("GIN");

    // Semantic search. Null until the background worker has embedded the product.
    // Shadow property for the same reason as SearchVector. Cosine distance, HNSW for approximate NN.
    builder.Property<Vector?>("Embedding")
      .HasColumnType($"vector({EmbeddingSettings.Dimensions})");
    builder.HasIndex("Embedding")
      .HasMethod("hnsw")
      .HasOperators("vector_cosine_ops");
  }
}
