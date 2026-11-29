using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveMfaSettingsToOwnTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // HAND-EDITED — the scaffolded migration did a blind DropColumn + CreateTable with
            // no data transfer, which would silently destroy every existing user's live MFA
            // state (enabled flags, encrypted TOTP secret) on deploy. Create the table FIRST,
            // copy every Users row's MFA columns into it, THEN drop the old columns.
            migrationBuilder.CreateTable(
                name: "MfaSettings",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsTotpMfaEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    TotpSecretEncrypted = table.Column<string>(type: "text", nullable: true),
                    TotpEnabledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PreferredMfaChannel = table.Column<int>(type: "integer", nullable: false),
                    IsEmailMfaEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    IsSmsMfaEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    IsWhatsAppMfaEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    IsPushMfaEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    DevicePushToken = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MfaSettings", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_MfaSettings_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Copy every existing user's MFA columns into the new table before the old columns
            // are dropped below. Covers all users, not just the seed row.
            migrationBuilder.Sql(
                """
                INSERT INTO "MfaSettings"
                    ("UserId", "IsTotpMfaEnabled", "TotpSecretEncrypted", "TotpEnabledAt",
                     "PreferredMfaChannel", "IsEmailMfaEnabled", "IsSmsMfaEnabled",
                     "IsWhatsAppMfaEnabled", "IsPushMfaEnabled", "DevicePushToken")
                SELECT
                    "Id", "IsTotpMfaEnabled", "TotpSecretEncrypted", "TotpEnabledAt",
                    "PreferredMfaChannel", "IsEmailMfaEnabled", "IsSmsMfaEnabled",
                    "IsWhatsAppMfaEnabled", "IsPushMfaEnabled", "DevicePushToken"
                FROM "Users";
                """);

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
                name: "IsTotpMfaEnabled",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IsWhatsAppMfaEnabled",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "PreferredMfaChannel",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "TotpEnabledAt",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "TotpSecretEncrypted",
                table: "Users");

            // NOTE: no separate InsertData for the seed user here (unlike the original
            // scaffold) — the bulk SQL copy above already inserted its row along with every
            // other user's, so a second insert would violate the new table's PK.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
                name: "IsTotpMfaEnabled",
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

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "TotpEnabledAt",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TotpSecretEncrypted",
                table: "Users",
                type: "text",
                nullable: true);

            // Copy every row back from MfaSettings into the restored Users columns before the
            // table is dropped below — symmetric with the copy performed in Up().
            migrationBuilder.Sql(
                """
                UPDATE "Users" u
                SET "IsTotpMfaEnabled" = m."IsTotpMfaEnabled",
                    "TotpSecretEncrypted" = m."TotpSecretEncrypted",
                    "TotpEnabledAt" = m."TotpEnabledAt",
                    "PreferredMfaChannel" = m."PreferredMfaChannel",
                    "IsEmailMfaEnabled" = m."IsEmailMfaEnabled",
                    "IsSmsMfaEnabled" = m."IsSmsMfaEnabled",
                    "IsWhatsAppMfaEnabled" = m."IsWhatsAppMfaEnabled",
                    "IsPushMfaEnabled" = m."IsPushMfaEnabled",
                    "DevicePushToken" = m."DevicePushToken"
                FROM "MfaSettings" m
                WHERE u."Id" = m."UserId";
                """);

            migrationBuilder.DropTable(
                name: "MfaSettings");
        }
    }
}
