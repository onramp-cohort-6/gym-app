using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUsernameNormalizedUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UsernameNormalized",
                table: "Users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            // Backfill from the display value. Existing values that break the S4a format rules
            // are copied as they are (the format applies on write, not retroactively).
            migrationBuilder.Sql(
                """
                UPDATE "Users"
                SET "UsernameNormalized" = lower(NULLIF(btrim("Username", E' \t\r\n'), ''))
                WHERE "Username" IS NOT NULL;
                """);

            // Guard: two non-deleted users whose usernames differ only by case/whitespace would
            // violate the unique index below. Abort with the offending names instead of picking
            // a winner. PostgreSQL DDL is transactional, so the abort leaves the schema untouched.
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    collisions text;
                BEGIN
                    SELECT string_agg(format('%s (%s users)', n, c), ', ')
                    INTO collisions
                    FROM (
                        SELECT "UsernameNormalized" AS n, count(*) AS c
                        FROM "Users"
                        WHERE "UsernameNormalized" IS NOT NULL AND "IsDeleted" = false
                        GROUP BY "UsernameNormalized"
                        HAVING count(*) > 1
                        ORDER BY "UsernameNormalized"
                        LIMIT 20
                    ) d;

                    IF collisions IS NOT NULL THEN
                        RAISE EXCEPTION 'Cannot make usernames unique: these usernames collide case-insensitively among non-deleted users: %. Rename or delete the duplicates, then re-run the migration.', collisions;
                    END IF;
                END $$;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Users_UsernameNormalized",
                table: "Users",
                column: "UsernameNormalized",
                unique: true,
                filter: "\"UsernameNormalized\" IS NOT NULL AND \"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_UsernameNormalized",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "UsernameNormalized",
                table: "Users");
        }
    }
}
