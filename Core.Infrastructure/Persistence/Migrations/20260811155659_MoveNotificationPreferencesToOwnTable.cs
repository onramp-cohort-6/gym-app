using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveNotificationPreferencesToOwnTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // HAND-EDITED — the scaffolded migration did a blind DropColumn + CreateTable with
            // no data transfer, which would silently destroy every existing user's saved
            // notification preferences. Create the table FIRST, copy every Users row's
            // NotificationPreferences JSON into it (best-effort, per-row exception-safe — the
            // old column was a manually-parsed, never-schema-enforced blob, so a single
            // malformed row must not abort the whole migration), THEN drop the old column.
            migrationBuilder.CreateTable(
                name: "NotificationSettings",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Desktop = table.Column<bool>(type: "boolean", nullable: false),
                    UnreadMessageBadge = table.Column<bool>(type: "boolean", nullable: false),
                    Email = table.Column<string>(type: "jsonb", nullable: false),
                    NotifyMeAbout = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationSettings", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_NotificationSettings_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Per-row exception-safe extraction: a BEGIN/EXCEPTION block around the cast means
            // one user's malformed (or null) NotificationPreferences value falls back to
            // defaults for that row only, instead of aborting the migration for every user.
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    r RECORD;
                    prefs jsonb;
                BEGIN
                    FOR r IN SELECT "Id", "NotificationPreferences" FROM "Users" LOOP
                        BEGIN
                            prefs := r."NotificationPreferences"::jsonb;
                        EXCEPTION WHEN others THEN
                            prefs := NULL;
                        END;

                        INSERT INTO "NotificationSettings"
                            ("UserId", "Desktop", "UnreadMessageBadge", "Email", "NotifyMeAbout")
                        VALUES (
                            r."Id",
                            COALESCE((prefs->>'desktop')::boolean, true),
                            COALESCE((prefs->>'unreadMessageBadge')::boolean, true),
                            COALESCE(prefs->'email', '["newsAndUpdate"]'::jsonb),
                            COALESCE(prefs->>'notifymeAbout', 'allActivity')
                        );
                    END LOOP;
                END $$;
                """);

            migrationBuilder.DropColumn(
                name: "NotificationPreferences",
                table: "Users");

            // NOTE: no separate InsertData for the seed user here (unlike the original
            // scaffold) — the bulk per-row copy above already inserted its row along with
            // every other user's, so a second insert would violate the new table's PK.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NotificationPreferences",
                table: "Users",
                type: "jsonb",
                nullable: true);

            // Composing a valid JSON object from typed columns is safe (unlike parsing
            // arbitrary text), so this direction needs no per-row exception handling.
            migrationBuilder.Sql(
                """
                UPDATE "Users" u
                SET "NotificationPreferences" = jsonb_build_object(
                        'desktop', n."Desktop",
                        'unreadMessageBadge', n."UnreadMessageBadge",
                        'email', n."Email"::jsonb,
                        'notifymeAbout', n."NotifyMeAbout"
                    )::text
                FROM "NotificationSettings" n
                WHERE u."Id" = n."UserId";
                """);

            migrationBuilder.DropTable(
                name: "NotificationSettings");
        }
    }
}
