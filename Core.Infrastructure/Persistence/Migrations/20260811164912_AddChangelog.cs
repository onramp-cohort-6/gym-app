using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddChangelog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChangelogReleases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ReleasedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChangelogReleases", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ChangelogEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangelogReleaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChangelogEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChangelogEntries_ChangelogReleases_ChangelogReleaseId",
                        column: x => x.ChangelogReleaseId,
                        principalTable: "ChangelogReleases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "ChangelogReleases",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "ReleasedAt", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000001205"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", new DateTimeOffset(new DateTime(2025, 9, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "1.3.5" },
                    { new Guid("00000000-0000-0000-0000-000000001206"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", new DateTimeOffset(new DateTime(2025, 10, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "1.3.6" },
                    { new Guid("00000000-0000-0000-0000-000000001207"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", new DateTimeOffset(new DateTime(2025, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "1.3.7" },
                    { new Guid("00000000-0000-0000-0000-000000001208"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", new DateTimeOffset(new DateTime(2026, 1, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "1.3.8" },
                    { new Guid("00000000-0000-0000-0000-000000001209"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", new DateTimeOffset(new DateTime(2026, 2, 28, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "1.3.9" },
                    { new Guid("00000000-0000-0000-0000-000000001210"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", new DateTimeOffset(new DateTime(2026, 4, 20, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "1.3.10" }
                });

            migrationBuilder.InsertData(
                table: "Permissions",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "Description", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[] { new Guid("00000000-0000-0000-0000-000000001101"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", "Publish and manage changelog releases", "changelog.manage", null, null });

            migrationBuilder.InsertData(
                table: "ChangelogEntries",
                columns: new[] { "Id", "ChangelogReleaseId", "Description", "SortOrder", "Type" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000001300"), new Guid("00000000-0000-0000-0000-000000001210"), "Dependency vulnerabilities", 0, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001310"), new Guid("00000000-0000-0000-0000-000000001209"), "Dependency vulnerabilities", 0, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001320"), new Guid("00000000-0000-0000-0000-000000001208"), "Input group z-index issue", 0, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001321"), new Guid("00000000-0000-0000-0000-000000001208"), "Carousel component", 1, 0 },
                    { new Guid("00000000-0000-0000-0000-000000001330"), new Guid("00000000-0000-0000-0000-000000001207"), "/ route not redirect automatically.", 0, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001331"), new Guid("00000000-0000-0000-0000-000000001207"), "RichTextEditor onBlur issue in IssueBody", 1, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001340"), new Guid("00000000-0000-0000-0000-000000001206"), "Type issue in useInfiniteScroll hook.", 0, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001341"), new Guid("00000000-0000-0000-0000-000000001206"), "Order of public route & protected route.", 1, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001342"), new Guid("00000000-0000-0000-0000-000000001206"), "npm dependencies vulnerability.", 2, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001350"), new Guid("00000000-0000-0000-0000-000000001205"), "Slider incorrectly working in rtl.", 0, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001351"), new Guid("00000000-0000-0000-0000-000000001205"), "SideNav menu border incorrectly aligned in rtl.", 1, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001352"), new Guid("00000000-0000-0000-0000-000000001205"), "Landing page side nav closed immediately after opening in mobile view.", 2, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001353"), new Guid("00000000-0000-0000-0000-000000001205"), "AI chat history gets cleared when closing the history panel in mobile view", 3, 4 },
                    { new Guid("00000000-0000-0000-0000-000000001354"), new Guid("00000000-0000-0000-0000-000000001205"), "'lockView' prop to Datepicker & Calendar component to prevent view switching", 4, 0 }
                });

            migrationBuilder.InsertData(
                table: "RolePermissions",
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000001101"), new Guid("00000000-0000-0000-0000-000000000000") },
                    { new Guid("00000000-0000-0000-0000-000000001101"), new Guid("00000000-0000-0000-0000-000000000001") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChangelogEntries_ChangelogReleaseId_SortOrder",
                table: "ChangelogEntries",
                columns: new[] { "ChangelogReleaseId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_ChangelogReleases_Version",
                table: "ChangelogReleases",
                column: "Version",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChangelogEntries");

            migrationBuilder.DropTable(
                name: "ChangelogReleases");

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001101"), new Guid("00000000-0000-0000-0000-000000000000") });

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000001101"), new Guid("00000000-0000-0000-0000-000000000001") });

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000001101"));
        }
    }
}
