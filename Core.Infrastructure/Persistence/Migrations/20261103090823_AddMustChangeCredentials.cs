using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMustChangeCredentials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "MustChangeCredentials",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000099"),
                column: "MustChangeCredentials",
                value: false);

            // The runtime-seeded platform admin (DatabaseSeeder) ships with the publicly
            // known development credentials — flag it so the first login forces a rotation.
            migrationBuilder.Sql(
                """
                UPDATE "Users"
                SET "MustChangeCredentials" = true
                WHERE "Id" = '00000000-0000-0000-0000-000000000100';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MustChangeCredentials",
                table: "Users");
        }
    }
}
