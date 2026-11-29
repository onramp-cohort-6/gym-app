using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedCloudflareStorageIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Seed the Cloudflare R2 media-storage row — Code/SettingsSchemaJson are set only here
            // (see AppIntegration.cs doc comments). Disabled and unconfigured by default; a
            // SuperAdmin fills in every field via PUT /api/v1/integrations/{id}, then flips
            // FileStorage:Provider to "Cloudflare" once a real upload round-trips in staging.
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
                    new Guid("00000000-0000-0000-0000-000000000602"),
                    "cloudflare-storage",
                    "Cloudflare R2",
                    "Media storage for avatars and integration icons (replaces local disk storage in production).",
                    null,
                    "ImageStorage",
                    false,
                    null,
                    "[{\"key\":\"accountId\",\"label\":\"Account ID\",\"type\":\"text\",\"required\":true},{\"key\":\"bucketName\",\"label\":\"Bucket Name\",\"type\":\"text\",\"required\":true},{\"key\":\"accessKeyId\",\"label\":\"Access Key ID\",\"type\":\"text\",\"required\":true},{\"key\":\"secretAccessKey\",\"label\":\"Secret Access Key\",\"type\":\"secret\",\"required\":true},{\"key\":\"publicBaseUrl\",\"label\":\"Public Base URL\",\"type\":\"text\",\"required\":true}]",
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
                keyValue: new Guid("00000000-0000-0000-0000-000000000602"));
        }
    }
}
