using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuperSaiyanEcom.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261218095138_AddPaymentEventIdAndNullableProviderFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "PaymentProviderId",
            table: "payments",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(256)",
            oldMaxLength: 256);

        migrationBuilder.AddColumn<string>(
            name: "PaymentEventId",
            table: "payments",
            type: "text",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_payments_PaymentEventId",
            table: "payments",
            column: "PaymentEventId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_payments_PaymentEventId",
            table: "payments");

        migrationBuilder.DropColumn(
            name: "PaymentEventId",
            table: "payments");

        migrationBuilder.AlterColumn<string>(
            name: "PaymentProviderId",
            table: "payments",
            type: "character varying(256)",
            maxLength: 256,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "character varying(256)",
            oldMaxLength: 256,
            oldNullable: true);
    }
}
