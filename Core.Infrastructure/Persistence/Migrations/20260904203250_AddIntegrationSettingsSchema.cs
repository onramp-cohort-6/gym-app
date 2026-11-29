using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIntegrationSettingsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SettingsJson",
                table: "AppIntegrations",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SettingsSchemaJson",
                table: "AppIntegrations",
                type: "jsonb",
                nullable: true);

            // Seed the Resend email-provider row — Code/SettingsSchemaJson are set only here and
            // are never accepted by any command/query DTO (see AppIntegration.cs doc comments).
            // Disabled and unconfigured by default; a SuperAdmin fills in SettingsJson (defaultFrom,
            // defaultFromDisplayName) and the encrypted API key via PUT /api/v1/integrations/{id}.
            migrationBuilder.InsertData(
                table: "AppIntegrations",
                columns: new[]
                {
                    "Id", "Code", "Name", "Description", "Img", "Category", "IsEnabled",
                    "SecretEncrypted", "SettingsSchemaJson", "SettingsJson", "CreatedAt", "CreatedBy",
                    "UpdatedAt", "UpdatedBy"
                },
                values: new object[]
                {
                    new Guid("00000000-0000-0000-0000-000000000601"),
                    "resend-email",
                    "Resend",
                    "Transactional email delivery for registration verification, invites, and password resets.",
                    null,
                    "Email",
                    false,
                    null,
                    "[{\"key\":\"apiKey\",\"label\":\"API Key\",\"type\":\"secret\",\"required\":true},{\"key\":\"defaultFrom\",\"label\":\"Default From\",\"type\":\"text\",\"required\":true},{\"key\":\"defaultFromDisplayName\",\"label\":\"Default From Display Name\",\"type\":\"text\",\"required\":false}]",
                    null,
                    new DateTimeOffset(new DateTime(2026, 9, 4, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                    null,
                    null,
                    null
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AppIntegrations",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000601"));

            migrationBuilder.DropColumn(
                name: "SettingsJson",
                table: "AppIntegrations");

            migrationBuilder.DropColumn(
                name: "SettingsSchemaJson",
                table: "AppIntegrations");
        }
    }
}
