using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPhoneLogin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NormalizedNumber",
                table: "PhoneNumbers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            // Existing confirmed numbers may already collide across accounts (nothing enforced uniqueness before). Resolve them
            // BEFORE the unique index: deleted accounts give theirs up, then the oldest confirmation keeps each number and the
            // others are unconfirmed and logged. See PhoneLoginMigrationSql for the exact rules.
            migrationBuilder.Sql(PhoneLoginMigrationSql.ClearDeletedAccounts);
            migrationBuilder.Sql(PhoneLoginMigrationSql.NormalizeAndResolveDuplicates);

            migrationBuilder.CreateIndex(
                name: "IX_PhoneNumbers_NormalizedNumber",
                table: "PhoneNumbers",
                column: "NormalizedNumber",
                unique: true,
                filter: "\"IsVerified\" AND \"NormalizedNumber\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The confirmations cleared by the duplicate resolution are not restored: the owners confirm those numbers again.
            migrationBuilder.DropIndex(
                name: "IX_PhoneNumbers_NormalizedNumber",
                table: "PhoneNumbers");

            migrationBuilder.DropColumn(
                name: "NormalizedNumber",
                table: "PhoneNumbers");
        }
    }
}
