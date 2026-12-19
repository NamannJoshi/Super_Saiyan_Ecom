using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuperSaiyanEcom.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261218123153_AddOrderShippingSnapshot : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_carts_shipping_addresses_ShippingAddressId",
            table: "carts");

        migrationBuilder.AlterColumn<string>(
            name: "Street",
            table: "shipping_addresses",
            type: "character varying(256)",
            maxLength: 256,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "State",
            table: "shipping_addresses",
            type: "character varying(128)",
            maxLength: 128,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "HouseNo",
            table: "shipping_addresses",
            type: "character varying(64)",
            maxLength: 64,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "City",
            table: "shipping_addresses",
            type: "character varying(128)",
            maxLength: 128,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AddColumn<string>(
            name: "Country",
            table: "shipping_addresses",
            type: "character varying(64)",
            maxLength: 64,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Phone",
            table: "shipping_addresses",
            type: "character varying(32)",
            maxLength: 32,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "PostalCode",
            table: "shipping_addresses",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "RecipientName",
            table: "shipping_addresses",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "ShipTo_City",
            table: "orders",
            type: "character varying(128)",
            maxLength: 128,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ShipTo_Country",
            table: "orders",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ShipTo_HouseNo",
            table: "orders",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ShipTo_Phone",
            table: "orders",
            type: "character varying(32)",
            maxLength: 32,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ShipTo_PostalCode",
            table: "orders",
            type: "character varying(16)",
            maxLength: 16,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ShipTo_RecipientName",
            table: "orders",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ShipTo_State",
            table: "orders",
            type: "character varying(128)",
            maxLength: 128,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ShipTo_Street",
            table: "orders",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true);

        migrationBuilder.AddForeignKey(
            name: "FK_carts_shipping_addresses_ShippingAddressId",
            table: "carts",
            column: "ShippingAddressId",
            principalTable: "shipping_addresses",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_carts_shipping_addresses_ShippingAddressId",
            table: "carts");

        migrationBuilder.DropColumn(
            name: "Country",
            table: "shipping_addresses");

        migrationBuilder.DropColumn(
            name: "Phone",
            table: "shipping_addresses");

        migrationBuilder.DropColumn(
            name: "PostalCode",
            table: "shipping_addresses");

        migrationBuilder.DropColumn(
            name: "RecipientName",
            table: "shipping_addresses");

        migrationBuilder.DropColumn(
            name: "ShipTo_City",
            table: "orders");

        migrationBuilder.DropColumn(
            name: "ShipTo_Country",
            table: "orders");

        migrationBuilder.DropColumn(
            name: "ShipTo_HouseNo",
            table: "orders");

        migrationBuilder.DropColumn(
            name: "ShipTo_Phone",
            table: "orders");

        migrationBuilder.DropColumn(
            name: "ShipTo_PostalCode",
            table: "orders");

        migrationBuilder.DropColumn(
            name: "ShipTo_RecipientName",
            table: "orders");

        migrationBuilder.DropColumn(
            name: "ShipTo_State",
            table: "orders");

        migrationBuilder.DropColumn(
            name: "ShipTo_Street",
            table: "orders");

        migrationBuilder.AlterColumn<string>(
            name: "Street",
            table: "shipping_addresses",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(256)",
            oldMaxLength: 256);

        migrationBuilder.AlterColumn<string>(
            name: "State",
            table: "shipping_addresses",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(128)",
            oldMaxLength: 128);

        migrationBuilder.AlterColumn<string>(
            name: "HouseNo",
            table: "shipping_addresses",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(64)",
            oldMaxLength: 64);

        migrationBuilder.AlterColumn<string>(
            name: "City",
            table: "shipping_addresses",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(128)",
            oldMaxLength: 128);

        migrationBuilder.AddForeignKey(
            name: "FK_carts_shipping_addresses_ShippingAddressId",
            table: "carts",
            column: "ShippingAddressId",
            principalTable: "shipping_addresses",
            principalColumn: "Id");
    }
}
