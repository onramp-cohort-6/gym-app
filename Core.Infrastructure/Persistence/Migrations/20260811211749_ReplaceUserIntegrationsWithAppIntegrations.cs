using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceUserIntegrationsWithAppIntegrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserIntegrations");

            migrationBuilder.DropTable(
                name: "Integrations");

            migrationBuilder.CreateTable(
                name: "AppIntegrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Img = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SecretEncrypted = table.Column<string>(type: "text", nullable: true),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppIntegrations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppIntegrations_Code",
                table: "AppIntegrations",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppIntegrations");

            migrationBuilder.CreateTable(
                name: "Integrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Desc = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Img = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Integrations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserIntegrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IntegrationId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserIntegrations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserIntegrations_Integrations_IntegrationId",
                        column: x => x.IntegrationId,
                        principalTable: "Integrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserIntegrations_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Integrations",
                columns: new[] { "Id", "Desc", "Img", "Name", "Type" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000001001"), "Connect your GitHub repositories", "/integrations/github.svg", "GitHub", "development" },
                    { new Guid("00000000-0000-0000-0000-000000001002"), "Real-time team messaging", "/integrations/slack.svg", "Slack", "communication" },
                    { new Guid("00000000-0000-0000-0000-000000001003"), "Google Workspace integration", "/integrations/google.svg", "Google", "productivity" },
                    { new Guid("00000000-0000-0000-0000-000000001004"), "Project and issue tracking", "/integrations/jira.svg", "Jira", "project-management" },
                    { new Guid("00000000-0000-0000-0000-000000001005"), "Visual project boards", "/integrations/trello.svg", "Trello", "project-management" },
                    { new Guid("00000000-0000-0000-0000-000000001006"), "All-in-one workspace", "/integrations/notion.svg", "Notion", "productivity" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserIntegrations_IntegrationId",
                table: "UserIntegrations",
                column: "IntegrationId");

            migrationBuilder.CreateIndex(
                name: "IX_UserIntegrations_UserId_IntegrationId",
                table: "UserIntegrations",
                columns: new[] { "UserId", "IntegrationId" },
                unique: true);
        }
    }
}
