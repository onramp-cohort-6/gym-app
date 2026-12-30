using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230183500_TurnMembershipsOffByDefault : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Plans and subscriptions wait for V2, like accounting (#432): gym.memberships starts off at platform level (0).
        // A row a platform admin already saved is overwritten once; the switch can be turned on again from the platform page.
        migrationBuilder.Sql(@"
            INSERT INTO ""FeatureSwitches"" (""Id"", ""Key"", ""Level"", ""ScopeId"", ""Enabled"", ""UpdatedAt"")
            VALUES ('00000000-0000-0000-0000-000000000432', 'gym.memberships', 0, '00000000-0000-0000-0000-000000000000', false, now())
            ON CONFLICT (""Key"", ""Level"", ""ScopeId"") DO UPDATE SET ""Enabled"" = false, ""UpdatedAt"" = now();");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // No row means on, which is the state before this migration.
        migrationBuilder.Sql(@"
            DELETE FROM ""FeatureSwitches""
            WHERE ""Key"" = 'gym.memberships' AND ""Level"" = 0 AND ""ScopeId"" = '00000000-0000-0000-0000-000000000000';");
    }
}
