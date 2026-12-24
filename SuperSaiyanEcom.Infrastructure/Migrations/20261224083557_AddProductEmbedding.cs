using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace SuperSaiyanEcom.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261224083557_AddProductEmbedding : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:vector", ",,");

        migrationBuilder.AddColumn<Vector>(
            name: "Embedding",
            table: "products",
            type: "vector(1536)",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_products_Embedding",
            table: "products",
            column: "Embedding")
            .Annotation("Npgsql:IndexMethod", "hnsw")
            .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_products_Embedding",
            table: "products");

        migrationBuilder.DropColumn(
            name: "Embedding",
            table: "products");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");
    }
}
