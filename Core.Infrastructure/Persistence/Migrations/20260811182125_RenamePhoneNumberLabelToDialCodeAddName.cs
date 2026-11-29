using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenamePhoneNumberLabelToDialCodeAddName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Label",
                table: "PhoneNumbers",
                newName: "DialCode");

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "PhoneNumbers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Name",
                table: "PhoneNumbers");

            migrationBuilder.RenameColumn(
                name: "DialCode",
                table: "PhoneNumbers",
                newName: "Label");
        }
    }
}
