using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuperSaiyanEcom.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261215122043_AddCart : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "Price",
            table: "products",
            type: "numeric(8,2)",
            precision: 8,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.CreateTable(
            name: "shipping_addresses",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                HouseNo = table.Column<string>(type: "text", nullable: false),
                Street = table.Column<string>(type: "text", nullable: false),
                City = table.Column<string>(type: "text", nullable: false),
                State = table.Column<string>(type: "text", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_shipping_addresses", x => x.Id);
                table.ForeignKey(
                    name: "FK_shipping_addresses_users_UserId",
                    column: x => x.UserId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "carts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                ShippingAddressId = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_carts", x => x.Id);
                table.ForeignKey(
                    name: "FK_carts_shipping_addresses_ShippingAddressId",
                    column: x => x.ShippingAddressId,
                    principalTable: "shipping_addresses",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_carts_users_UserId",
                    column: x => x.UserId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "cart_items",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CartId = table.Column<Guid>(type: "uuid", nullable: false),
                ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                Price = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_cart_items", x => x.Id);
                table.CheckConstraint("CX_CartItem_Quantity_Positive", "\"Quantity\" > 0");
                table.ForeignKey(
                    name: "FK_cart_items_carts_CartId",
                    column: x => x.CartId,
                    principalTable: "carts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_cart_items_products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_cart_items_CartId_ProductId",
            table: "cart_items",
            columns: new[] { "CartId", "ProductId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_cart_items_ProductId",
            table: "cart_items",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_carts_ShippingAddressId",
            table: "carts",
            column: "ShippingAddressId");

        migrationBuilder.CreateIndex(
            name: "IX_carts_UserId_Status",
            table: "carts",
            columns: new[] { "UserId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_shipping_addresses_UserId_IsActive",
            table: "shipping_addresses",
            columns: new[] { "UserId", "IsActive" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "cart_items");

        migrationBuilder.DropTable(
            name: "carts");

        migrationBuilder.DropTable(
            name: "shipping_addresses");

        migrationBuilder.DropColumn(
            name: "Price",
            table: "products");
    }
}
