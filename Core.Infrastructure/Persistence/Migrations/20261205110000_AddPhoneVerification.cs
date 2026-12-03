using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPhoneVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsVerified",
                table: "PhoneNumbers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "VerifiedAt",
                table: "PhoneNumbers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PhoneVerificationCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PhoneNumberId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CodeHash = table.Column<string>(type: "text", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ConsumedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FailedAttempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhoneVerificationCodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhoneVerificationCodes_PhoneNumbers_PhoneNumberId",
                        column: x => x.PhoneNumberId,
                        principalTable: "PhoneNumbers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PhoneVerificationCodes_PhoneNumberId_CreatedAt",
                table: "PhoneVerificationCodes",
                columns: new[] { "PhoneNumberId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PhoneVerificationCodes_UserId_CreatedAt",
                table: "PhoneVerificationCodes",
                columns: new[] { "UserId", "CreatedAt" });

            // A user who already switched on SMS or WhatsApp MFA proved control of the number that receives those codes (they
            // confirmed it with a code), so that number (the oldest, which is the one the channels deliver to) starts out
            // confirmed. Every other existing number starts unconfirmed.
            migrationBuilder.Sql(
                """
                UPDATE "PhoneNumbers" SET "IsVerified" = TRUE, "VerifiedAt" = CURRENT_TIMESTAMP
                WHERE "Id" IN (
                    SELECT DISTINCT ON (pn."UserId") pn."Id"
                    FROM "PhoneNumbers" pn
                    JOIN "MfaSettings" m ON m."UserId" = pn."UserId"
                    WHERE m."IsSmsMfaEnabled" OR m."IsWhatsAppMfaEnabled"
                    ORDER BY pn."UserId", pn."CreatedAt", pn."Id");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PhoneVerificationCodes");

            migrationBuilder.DropColumn(
                name: "IsVerified",
                table: "PhoneNumbers");

            migrationBuilder.DropColumn(
                name: "VerifiedAt",
                table: "PhoneNumbers");
        }
    }
}
