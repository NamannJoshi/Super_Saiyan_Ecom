using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuperSaiyanEcom.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261231090120_AddPaymentCheckoutSessionId : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CheckoutSessionId",
            table: "payments",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_payments_CheckoutSessionId",
            table: "payments",
            column: "CheckoutSessionId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_payments_CheckoutSessionId",
            table: "payments");

        migrationBuilder.DropColumn(
            name: "CheckoutSessionId",
            table: "payments");
    }
}
