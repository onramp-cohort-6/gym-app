using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Adds the Integrations-page keys to the seeded settings schemas (the schema is set only by
    /// migration, see <c>AppIntegration.SettingsSchemaJson</c>): saved Resend templates, and the
    /// configurable send limits for Resend, Twilio and Firebase. Every new key is an optional
    /// <c>text</c> value; an empty value means "use the built-in default". No data is touched
    /// other than the three schema strings, and Down restores the previous ones.
    /// </summary>
    public partial class ExtendIntegrationSettingsSchemas : Migration
    {
        private const string ResendId = "00000000-0000-0000-0000-000000000601";
        private const string TwilioId = "00000000-0000-0000-0000-000000000603";
        private const string FirebaseId = "00000000-0000-0000-0000-000000000604";

        private const string ResendBefore =
            "[{\"key\":\"apiKey\",\"label\":\"API Key\",\"type\":\"secret\",\"required\":true},{\"key\":\"defaultFrom\",\"label\":\"Default From\",\"type\":\"text\",\"required\":true},{\"key\":\"defaultFromDisplayName\",\"label\":\"Default From Display Name\",\"type\":\"text\",\"required\":false}]";
        private const string ResendAfter =
            "[{\"key\":\"apiKey\",\"label\":\"API Key\",\"type\":\"secret\",\"required\":true},{\"key\":\"defaultFrom\",\"label\":\"Default From\",\"type\":\"text\",\"required\":true},{\"key\":\"defaultFromDisplayName\",\"label\":\"Default From Display Name\",\"type\":\"text\",\"required\":false},"
            + "{\"key\":\"templatesJson\",\"label\":\"Saved templates\",\"type\":\"text\",\"required\":false},"
            + "{\"key\":\"inviteCooldownMinutes\",\"label\":\"Invite cooldown (minutes)\",\"type\":\"text\",\"required\":false},"
            + "{\"key\":\"passwordResetCooldownMinutes\",\"label\":\"Password reset cooldown (minutes)\",\"type\":\"text\",\"required\":false},"
            + "{\"key\":\"verificationCooldownSeconds\",\"label\":\"Verification code cooldown (seconds)\",\"type\":\"text\",\"required\":false},"
            + "{\"key\":\"maxCodesPerHour\",\"label\":\"Max codes per hour per person\",\"type\":\"text\",\"required\":false}]";

        private const string TwilioBefore =
            "[{\"key\":\"accountSid\",\"label\":\"Account SID\",\"type\":\"text\",\"required\":true},{\"key\":\"authToken\",\"label\":\"Auth Token\",\"type\":\"secret\",\"required\":true},{\"key\":\"fromPhoneNumber\",\"label\":\"From Phone Number\",\"type\":\"text\",\"required\":true}]";
        private const string TwilioAfter =
            "[{\"key\":\"accountSid\",\"label\":\"Account SID\",\"type\":\"text\",\"required\":true},{\"key\":\"authToken\",\"label\":\"Auth Token\",\"type\":\"secret\",\"required\":true},{\"key\":\"fromPhoneNumber\",\"label\":\"From Phone Number\",\"type\":\"text\",\"required\":true},"
            + "{\"key\":\"smsCooldownSeconds\",\"label\":\"SMS cooldown (seconds)\",\"type\":\"text\",\"required\":false},"
            + "{\"key\":\"whatsappCooldownSeconds\",\"label\":\"WhatsApp cooldown (seconds)\",\"type\":\"text\",\"required\":false},"
            + "{\"key\":\"maxMessagesPerHour\",\"label\":\"Max messages per hour per person\",\"type\":\"text\",\"required\":false}]";

        private const string FirebaseBefore =
            "[{\"key\":\"projectId\",\"label\":\"Project ID\",\"type\":\"text\",\"required\":true},{\"key\":\"serviceAccountJson\",\"label\":\"Service Account JSON\",\"type\":\"secret\",\"required\":true}]";
        private const string FirebaseAfter =
            "[{\"key\":\"projectId\",\"label\":\"Project ID\",\"type\":\"text\",\"required\":true},{\"key\":\"serviceAccountJson\",\"label\":\"Service Account JSON\",\"type\":\"secret\",\"required\":true},"
            + "{\"key\":\"pushCooldownSeconds\",\"label\":\"Push cooldown (seconds)\",\"type\":\"text\",\"required\":false}]";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(table: "AppIntegrations", keyColumn: "Id", keyValue: new Guid(ResendId), column: "SettingsSchemaJson", value: ResendAfter);
            migrationBuilder.UpdateData(table: "AppIntegrations", keyColumn: "Id", keyValue: new Guid(TwilioId), column: "SettingsSchemaJson", value: TwilioAfter);
            migrationBuilder.UpdateData(table: "AppIntegrations", keyColumn: "Id", keyValue: new Guid(FirebaseId), column: "SettingsSchemaJson", value: FirebaseAfter);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(table: "AppIntegrations", keyColumn: "Id", keyValue: new Guid(ResendId), column: "SettingsSchemaJson", value: ResendBefore);
            migrationBuilder.UpdateData(table: "AppIntegrations", keyColumn: "Id", keyValue: new Guid(TwilioId), column: "SettingsSchemaJson", value: TwilioBefore);
            migrationBuilder.UpdateData(table: "AppIntegrations", keyColumn: "Id", keyValue: new Guid(FirebaseId), column: "SettingsSchemaJson", value: FirebaseBefore);
        }
    }
}
