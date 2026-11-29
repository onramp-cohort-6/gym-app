using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameTwoFactorEnabledToIsTotpEnabled : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // EF's diff heuristic mis-paired this rename (TwoFactorEnabled -> IsWhatsAppMfaEnabled)
            // when scaffolded alongside several new bool columns. Hand-corrected to the actual
            // rename (TwoFactorEnabled -> IsTotpEnabled) plus the genuinely new columns below.
            migrationBuilder.RenameColumn(
                name: "TwoFactorEnabled",
                table: "Users",
                newName: "IsTotpEnabled");

            migrationBuilder.AddColumn<string>(
                name: "DevicePushToken",
                table: "Users",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsEmailMfaEnabled",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPushMfaEnabled",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsSmsMfaEnabled",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsWhatsAppMfaEnabled",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PreferredMfaChannel",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "MfaOneTimeCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Channel = table.Column<int>(type: "integer", nullable: false),
                    CodeHash = table.Column<string>(type: "text", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UsedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MfaOneTimeCodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MfaOneTimeCodes_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000099"),
                columns: new[] { "DevicePushToken", "IsEmailMfaEnabled", "IsPushMfaEnabled", "IsSmsMfaEnabled", "IsWhatsAppMfaEnabled", "PreferredMfaChannel" },
                values: new object[] { null, false, false, false, false, 0 });

            migrationBuilder.CreateIndex(
                name: "IX_MfaOneTimeCodes_UserId_Channel_CodeHash",
                table: "MfaOneTimeCodes",
                columns: new[] { "UserId", "Channel", "CodeHash" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MfaOneTimeCodes");

            migrationBuilder.DropColumn(
                name: "DevicePushToken",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IsEmailMfaEnabled",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IsPushMfaEnabled",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IsSmsMfaEnabled",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IsWhatsAppMfaEnabled",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "PreferredMfaChannel",
                table: "Users");

            migrationBuilder.RenameColumn(
                name: "IsTotpEnabled",
                table: "Users",
                newName: "TwoFactorEnabled");
        }
    }
}
