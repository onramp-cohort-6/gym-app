using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMfaChannelSwitches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "MfaResetDelegated",
                table: "Workspaces",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "MfaEmailEnabled",
                table: "AppSettings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "MfaPushEnabled",
                table: "AppSettings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "MfaRetireDeadline",
                table: "AppSettings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MfaRetiringChannel",
                table: "AppSettings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MfaSmsEnabled",
                table: "AppSettings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "MfaTotpEnabled",
                table: "AppSettings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "MfaWhatsAppEnabled",
                table: "AppSettings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.UpdateData(
                table: "AppSettings",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-0000000000a0"),
                columns: new[] { "MfaEmailEnabled", "MfaPushEnabled", "MfaRetireDeadline", "MfaRetiringChannel", "MfaSmsEnabled", "MfaTotpEnabled", "MfaWhatsAppEnabled" },
                values: new object[] { true, true, null, null, true, true, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MfaResetDelegated",
                table: "Workspaces");

            migrationBuilder.DropColumn(
                name: "MfaEmailEnabled",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "MfaPushEnabled",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "MfaRetireDeadline",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "MfaRetiringChannel",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "MfaSmsEnabled",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "MfaTotpEnabled",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "MfaWhatsAppEnabled",
                table: "AppSettings");
        }
    }
}
