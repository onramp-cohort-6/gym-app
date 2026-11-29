using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveInstallationMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The mode and the sign-up pause become feature switches. Keep an existing installation's behaviour:
            // Single mode closed public sign-up and self-service organisation creation, a paused sign-up closed sign-up.
            migrationBuilder.Sql(@"
                INSERT INTO ""FeatureSwitches"" (""Id"", ""Key"", ""Level"", ""ScopeId"", ""Enabled"", ""UpdatedAt"")
                SELECT gen_random_uuid(), k, 0, '00000000-0000-0000-0000-000000000000', false, now()
                FROM ""AppSettings"", unnest(ARRAY['signUp', 'workspaceCreation']) AS k
                WHERE ""InstallationMode"" = 0
                ON CONFLICT (""Key"", ""Level"", ""ScopeId"") DO NOTHING;

                INSERT INTO ""FeatureSwitches"" (""Id"", ""Key"", ""Level"", ""ScopeId"", ""Enabled"", ""UpdatedAt"")
                SELECT gen_random_uuid(), 'signUp', 0, '00000000-0000-0000-0000-000000000000', false, now()
                FROM ""AppSettings""
                WHERE ""SignUpPaused""
                ON CONFLICT (""Key"", ""Level"", ""ScopeId"") DO NOTHING;");

            migrationBuilder.DropColumn(
                name: "InstallationMode",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "SignUpPaused",
                table: "AppSettings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "InstallationMode",
                table: "AppSettings",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "SignUpPaused",
                table: "AppSettings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "AppSettings",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-0000000000a0"),
                column: "InstallationMode",
                value: 1);
        }
    }
}
