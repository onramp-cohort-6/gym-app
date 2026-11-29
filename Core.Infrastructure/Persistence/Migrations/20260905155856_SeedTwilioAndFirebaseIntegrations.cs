using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedTwilioAndFirebaseIntegrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Seeds for Phase 14 (SMS) / Phase 18 (WhatsApp, shares this same twilio row) and
            // Phase 15 (Push). Both disabled and unconfigured by default — see AppIntegration.cs
            // doc comments for why Code/SettingsSchemaJson are set only via migration.
            migrationBuilder.InsertData(
                table: "AppIntegrations",
                columns: new[]
                {
                    "Id", "Code", "Name", "Description", "Img", "Category", "IsEnabled",
                    "SecretEncrypted", "SettingsSchemaJson", "SettingsJson", "CreatedAt", "CreatedBy",
                    "UpdatedAt", "UpdatedBy"
                },
                values: new object[,]
                {
                    {
                        new Guid("00000000-0000-0000-0000-000000000603"),
                        "twilio",
                        "Twilio",
                        "SMS and WhatsApp message delivery — one account covers both channels.",
                        null,
                        "Messaging",
                        false,
                        null,
                        "[{\"key\":\"accountSid\",\"label\":\"Account SID\",\"type\":\"text\",\"required\":true},{\"key\":\"authToken\",\"label\":\"Auth Token\",\"type\":\"secret\",\"required\":true},{\"key\":\"fromPhoneNumber\",\"label\":\"From Phone Number\",\"type\":\"text\",\"required\":true}]",
                        null,
                        new DateTimeOffset(new DateTime(2026, 9, 5, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                        null,
                        null,
                        null
                    },
                    {
                        new Guid("00000000-0000-0000-0000-000000000604"),
                        "firebase-push",
                        "Firebase Cloud Messaging",
                        "Web and mobile push notification delivery.",
                        null,
                        "Push",
                        false,
                        null,
                        "[{\"key\":\"projectId\",\"label\":\"Project ID\",\"type\":\"text\",\"required\":true},{\"key\":\"serviceAccountJson\",\"label\":\"Service Account JSON\",\"type\":\"secret\",\"required\":true}]",
                        null,
                        new DateTimeOffset(new DateTime(2026, 9, 5, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                        null,
                        null,
                        null
                    }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AppIntegrations",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000603"));

            migrationBuilder.DeleteData(
                table: "AppIntegrations",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000604"));
        }
    }
}
