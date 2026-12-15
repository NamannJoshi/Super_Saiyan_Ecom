using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuperSaiyanEcom.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261215090916_AddProductSurr : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "products",
            type: "character varying(1256)",
            maxLength: 1256,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(1256)",
            oldMaxLength: 1256);

        migrationBuilder.AddColumn<Guid>(
            name: "CategoryId",
            table: "products",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.AddColumn<string[]>(
            name: "ImageUrls",
            table: "products",
            type: "text[]",
            maxLength: 6,
            nullable: false,
            defaultValue: new string[0]);

        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "products",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "QuantityInStock",
            table: "products",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "product_categories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(156)", maxLength: 156, nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                ImageUrl = table.Column<string>(type: "text", nullable: true),
                ParentCategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_product_categories", x => x.Id);
                table.ForeignKey(
                    name: "FK_product_categories_product_categories_ParentCategoryId",
                    column: x => x.ParentCategoryId,
                    principalTable: "product_categories",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "users",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Username = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                Email = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                HashedPassword = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                ProfileImageUrl = table.Column<string>(type: "text", nullable: true),
                Role = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "reviews",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CommentBody = table.Column<string>(type: "character varying(1256)", maxLength: 1256, nullable: false),
                Rating = table.Column<decimal>(type: "numeric", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_reviews", x => x.Id);
                table.ForeignKey(
                    name: "FK_reviews_products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_reviews_users_UserId",
                    column: x => x.UserId,
                    principalTable: "users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_products_CategoryId",
            table: "products",
            column: "CategoryId");

        migrationBuilder.AddCheckConstraint(
            name: "CX_Product_Stock_Non_Negative",
            table: "products",
            sql: "\"QuantityInStock\" >= 0");

        migrationBuilder.CreateIndex(
            name: "IX_product_categories_ParentCategoryId",
            table: "product_categories",
            column: "ParentCategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_reviews_ProductId",
            table: "reviews",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_reviews_UserId",
            table: "reviews",
            column: "UserId");

        migrationBuilder.AddForeignKey(
            name: "FK_products_product_categories_CategoryId",
            table: "products",
            column: "CategoryId",
            principalTable: "product_categories",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_products_product_categories_CategoryId",
            table: "products");

        migrationBuilder.DropTable(
            name: "product_categories");

        migrationBuilder.DropTable(
            name: "reviews");

        migrationBuilder.DropTable(
            name: "users");

        migrationBuilder.DropIndex(
            name: "IX_products_CategoryId",
            table: "products");

        migrationBuilder.DropCheckConstraint(
            name: "CX_Product_Stock_Non_Negative",
            table: "products");

        migrationBuilder.DropColumn(
            name: "CategoryId",
            table: "products");

        migrationBuilder.DropColumn(
            name: "ImageUrls",
            table: "products");

        migrationBuilder.DropColumn(
            name: "IsActive",
            table: "products");

        migrationBuilder.DropColumn(
            name: "QuantityInStock",
            table: "products");

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "products",
            type: "character varying(1256)",
            maxLength: 1256,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "character varying(1256)",
            oldMaxLength: 1256,
            oldNullable: true);
    }
}
