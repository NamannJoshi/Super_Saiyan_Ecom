using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuperSaiyanEcom.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261231095041_AddOutboxEmails : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "outbox_emails",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ToAddress = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                Subject = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                HtmlBody = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastError = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_outbox_emails", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_outbox_emails_NextAttemptAt",
            table: "outbox_emails",
            column: "NextAttemptAt",
            filter: "\"SentAt\" IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "outbox_emails");
    }
}
