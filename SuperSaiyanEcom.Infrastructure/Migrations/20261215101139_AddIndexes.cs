using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuperSaiyanEcom.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261215101139_AddIndexes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_reviews_ProductId",
            table: "reviews");

        migrationBuilder.DropIndex(
            name: "IX_products_CategoryId",
            table: "products");

        migrationBuilder.CreateIndex(
            name: "IX_users_Email",
            table: "users",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_reviews_ProductId_CreatedAt",
            table: "reviews",
            columns: new[] { "ProductId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_products_CategoryId_IsActive",
            table: "products",
            columns: new[] { "CategoryId", "IsActive" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_users_Email",
            table: "users");

        migrationBuilder.DropIndex(
            name: "IX_reviews_ProductId_CreatedAt",
            table: "reviews");

        migrationBuilder.DropIndex(
            name: "IX_products_CategoryId_IsActive",
            table: "products");

        migrationBuilder.CreateIndex(
            name: "IX_reviews_ProductId",
            table: "reviews",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_products_CategoryId",
            table: "products",
            column: "CategoryId");
    }
}
