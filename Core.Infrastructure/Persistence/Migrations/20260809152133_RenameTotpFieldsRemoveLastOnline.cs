using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameTotpFieldsRemoveLastOnline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastOnline",
                table: "Users");

            migrationBuilder.RenameColumn(
                name: "TwoFactorSecretEncrypted",
                table: "Users",
                newName: "TotpSecretEncrypted");

            migrationBuilder.RenameColumn(
                name: "TwoFactorEnabledAt",
                table: "Users",
                newName: "TotpEnabledAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TotpSecretEncrypted",
                table: "Users",
                newName: "TwoFactorSecretEncrypted");

            migrationBuilder.RenameColumn(
                name: "TotpEnabledAt",
                table: "Users",
                newName: "TwoFactorEnabledAt");

            migrationBuilder.AddColumn<long>(
                name: "LastOnline",
                table: "Users",
                type: "bigint",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000099"),
                column: "LastOnline",
                value: null);
        }
    }
}
