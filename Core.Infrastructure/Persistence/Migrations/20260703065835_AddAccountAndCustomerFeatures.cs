using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountAndCustomerFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DialCode",
                table: "Users",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FirstName",
                table: "Users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastName",
                table: "Users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Location",
                table: "Users",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NotificationPreferences",
                table: "Users",
                type: "jsonb",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Img = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Role = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LastOnline = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    TotalSpending = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    IsVerified = table.Column<bool>(type: "boolean", nullable: false),
                    PersonalInfo = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Integrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Desc = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Img = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Integrations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserActivityGroups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserActivityGroups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerActivityGroups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerActivityGroups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerActivityGroups_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomerOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Item = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Date = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerOrders_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomerPaymentMethods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CardHolderName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CardType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ExpMonth = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    ExpYear = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    Last4Number = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    Primary = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerPaymentMethods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerPaymentMethods_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomerSubscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Plan = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Billing = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NextPaymentDate = table.Column<long>(type: "bigint", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerSubscriptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerSubscriptions_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserIntegrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    IntegrationId = table.Column<Guid>(type: "uuid", nullable: false),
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

            migrationBuilder.CreateTable(
                name: "UserActivityEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DateTime = table.Column<long>(type: "bigint", nullable: false),
                    Ticket = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    UserName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    UserImg = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Comment = table.Column<string>(type: "text", nullable: true),
                    Tags = table.Column<string>(type: "jsonb", nullable: true),
                    Files = table.Column<string>(type: "jsonb", nullable: true),
                    Assignee = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserActivityEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserActivityEvents_UserActivityGroups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "UserActivityGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomerActivityEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DateTime = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerActivityEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerActivityEvents_CustomerActivityGroups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "CustomerActivityGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Customers",
                columns: new[] { "Id", "Email", "FirstName", "Img", "IsVerified", "LastName", "LastOnline", "Name", "PersonalInfo", "Role", "Status", "Title", "TotalSpending" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000002001"), "alice.walker@demo.com", "Alice", null, false, "Walker", 1751404800L, "Alice Walker", "{\"location\":\"New York, USA\",\"address\":\"123 Main St\",\"postcode\":\"10001\",\"city\":\"New York\",\"country\":\"US\",\"dialCode\":\"\\u002B1\",\"birthday\":\"1990-01-01\",\"phoneNumber\":\"\\u002B1 555 0100\",\"facebook\":\"\",\"twitter\":\"\",\"pinterest\":\"\",\"linkedIn\":\"\"}", "Customer", "active", null, 100m },
                    { new Guid("00000000-0000-0000-0000-000000002002"), "bob.smith@demo.com", "Bob", null, false, "Smith", 1751318400L, "Bob Smith", "{\"location\":\"New York, USA\",\"address\":\"123 Main St\",\"postcode\":\"10001\",\"city\":\"New York\",\"country\":\"US\",\"dialCode\":\"\\u002B1\",\"birthday\":\"1990-01-01\",\"phoneNumber\":\"\\u002B1 555 0100\",\"facebook\":\"\",\"twitter\":\"\",\"pinterest\":\"\",\"linkedIn\":\"\"}", "Member", "active", null, 200m },
                    { new Guid("00000000-0000-0000-0000-000000002003"), "carol.jones@demo.com", "Carol", null, false, "Jones", 1751232000L, "Carol Jones", "{\"location\":\"New York, USA\",\"address\":\"123 Main St\",\"postcode\":\"10001\",\"city\":\"New York\",\"country\":\"US\",\"dialCode\":\"\\u002B1\",\"birthday\":\"1990-01-01\",\"phoneNumber\":\"\\u002B1 555 0100\",\"facebook\":\"\",\"twitter\":\"\",\"pinterest\":\"\",\"linkedIn\":\"\"}", "Customer", "blocked", null, 300m },
                    { new Guid("00000000-0000-0000-0000-000000002004"), "david.brown@demo.com", "David", null, false, "Brown", 1751145600L, "David Brown", "{\"location\":\"New York, USA\",\"address\":\"123 Main St\",\"postcode\":\"10001\",\"city\":\"New York\",\"country\":\"US\",\"dialCode\":\"\\u002B1\",\"birthday\":\"1990-01-01\",\"phoneNumber\":\"\\u002B1 555 0100\",\"facebook\":\"\",\"twitter\":\"\",\"pinterest\":\"\",\"linkedIn\":\"\"}", "VIP", "active", null, 400m },
                    { new Guid("00000000-0000-0000-0000-000000002005"), "eve.davis@demo.com", "Eve", null, false, "Davis", 1751059200L, "Eve Davis", "{\"location\":\"New York, USA\",\"address\":\"123 Main St\",\"postcode\":\"10001\",\"city\":\"New York\",\"country\":\"US\",\"dialCode\":\"\\u002B1\",\"birthday\":\"1990-01-01\",\"phoneNumber\":\"\\u002B1 555 0100\",\"facebook\":\"\",\"twitter\":\"\",\"pinterest\":\"\",\"linkedIn\":\"\"}", "Customer", "active", null, 500m }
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

            migrationBuilder.InsertData(
                table: "UserActivityGroups",
                columns: new[] { "Id", "Date", "UserId" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000003000"), 1751404800L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003001"), 1751318400L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003002"), 1751232000L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003003"), 1751145600L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003004"), 1751059200L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003005"), 1750972800L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003006"), 1750886400L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003007"), 1750800000L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003008"), 1750713600L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003009"), 1750627200L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003010"), 1750540800L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003011"), 1750454400L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003012"), 1750368000L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003013"), 1750281600L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003014"), 1750195200L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003015"), 1750108800L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003016"), 1750022400L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003017"), 1749936000L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003018"), 1749849600L, new Guid("00000000-0000-0000-0000-000000000099") },
                    { new Guid("00000000-0000-0000-0000-000000003019"), 1749763200L, new Guid("00000000-0000-0000-0000-000000000099") }
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "AvatarUrl", "CreatedAt", "CreatedBy", "DateOfBirth", "DialCode", "DisplayName", "Email", "Facebook", "FirstName", "IsActive", "IsDeleted", "LastName", "LastOnline", "LinkedIn", "Location", "NotificationPreferences", "PasswordHash", "PhoneNumber", "Pinterest", "RoleId", "TenantId", "Twitter", "UpdatedAt", "UpdatedBy", "Username" },
                values: new object[] { new Guid("00000000-0000-0000-0000-000000000099"), null, new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, null, "Seed User", "seed@system.local", null, null, true, false, null, null, null, null, null, "seed-placeholder", null, null, new Guid("00000000-0000-0000-0000-000000000002"), new Guid("00000000-0000-0000-0000-000000000010"), null, null, null, null });

            migrationBuilder.InsertData(
                table: "CustomerActivityGroups",
                columns: new[] { "Id", "CustomerId", "Date" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000100000000"), new Guid("00000000-0000-0000-0000-000000002001"), 1751404800L },
                    { new Guid("00000000-0000-0000-0000-000100000001"), new Guid("00000000-0000-0000-0000-000000002001"), 1751361600L },
                    { new Guid("00000000-0000-0000-0000-000100000002"), new Guid("00000000-0000-0000-0000-000000002001"), 1751318400L },
                    { new Guid("00000000-0000-0000-0000-000100000003"), new Guid("00000000-0000-0000-0000-000000002001"), 1751275200L },
                    { new Guid("00000000-0000-0000-0000-000100000004"), new Guid("00000000-0000-0000-0000-000000002001"), 1751232000L },
                    { new Guid("00000000-0000-0000-0000-000100000005"), new Guid("00000000-0000-0000-0000-000000002001"), 1751188800L },
                    { new Guid("00000000-0000-0000-0000-000100000006"), new Guid("00000000-0000-0000-0000-000000002001"), 1751145600L },
                    { new Guid("00000000-0000-0000-0000-000100000007"), new Guid("00000000-0000-0000-0000-000000002001"), 1751102400L },
                    { new Guid("00000000-0000-0000-0000-000100000008"), new Guid("00000000-0000-0000-0000-000000002001"), 1751059200L },
                    { new Guid("00000000-0000-0000-0000-000100000009"), new Guid("00000000-0000-0000-0000-000000002001"), 1751016000L },
                    { new Guid("00000000-0000-0000-0000-000200000000"), new Guid("00000000-0000-0000-0000-000000002002"), 1750972800L },
                    { new Guid("00000000-0000-0000-0000-000200000001"), new Guid("00000000-0000-0000-0000-000000002002"), 1750929600L },
                    { new Guid("00000000-0000-0000-0000-000200000002"), new Guid("00000000-0000-0000-0000-000000002002"), 1750886400L },
                    { new Guid("00000000-0000-0000-0000-000200000003"), new Guid("00000000-0000-0000-0000-000000002002"), 1750843200L },
                    { new Guid("00000000-0000-0000-0000-000200000004"), new Guid("00000000-0000-0000-0000-000000002002"), 1750800000L },
                    { new Guid("00000000-0000-0000-0000-000200000005"), new Guid("00000000-0000-0000-0000-000000002002"), 1750756800L },
                    { new Guid("00000000-0000-0000-0000-000200000006"), new Guid("00000000-0000-0000-0000-000000002002"), 1750713600L },
                    { new Guid("00000000-0000-0000-0000-000200000007"), new Guid("00000000-0000-0000-0000-000000002002"), 1750670400L },
                    { new Guid("00000000-0000-0000-0000-000200000008"), new Guid("00000000-0000-0000-0000-000000002002"), 1750627200L },
                    { new Guid("00000000-0000-0000-0000-000200000009"), new Guid("00000000-0000-0000-0000-000000002002"), 1750584000L },
                    { new Guid("00000000-0000-0000-0000-000300000000"), new Guid("00000000-0000-0000-0000-000000002003"), 1750540800L },
                    { new Guid("00000000-0000-0000-0000-000300000001"), new Guid("00000000-0000-0000-0000-000000002003"), 1750497600L },
                    { new Guid("00000000-0000-0000-0000-000300000002"), new Guid("00000000-0000-0000-0000-000000002003"), 1750454400L },
                    { new Guid("00000000-0000-0000-0000-000300000003"), new Guid("00000000-0000-0000-0000-000000002003"), 1750411200L },
                    { new Guid("00000000-0000-0000-0000-000300000004"), new Guid("00000000-0000-0000-0000-000000002003"), 1750368000L },
                    { new Guid("00000000-0000-0000-0000-000300000005"), new Guid("00000000-0000-0000-0000-000000002003"), 1750324800L },
                    { new Guid("00000000-0000-0000-0000-000300000006"), new Guid("00000000-0000-0000-0000-000000002003"), 1750281600L },
                    { new Guid("00000000-0000-0000-0000-000300000007"), new Guid("00000000-0000-0000-0000-000000002003"), 1750238400L },
                    { new Guid("00000000-0000-0000-0000-000300000008"), new Guid("00000000-0000-0000-0000-000000002003"), 1750195200L },
                    { new Guid("00000000-0000-0000-0000-000300000009"), new Guid("00000000-0000-0000-0000-000000002003"), 1750152000L },
                    { new Guid("00000000-0000-0000-0000-000400000000"), new Guid("00000000-0000-0000-0000-000000002004"), 1750108800L },
                    { new Guid("00000000-0000-0000-0000-000400000001"), new Guid("00000000-0000-0000-0000-000000002004"), 1750065600L },
                    { new Guid("00000000-0000-0000-0000-000400000002"), new Guid("00000000-0000-0000-0000-000000002004"), 1750022400L },
                    { new Guid("00000000-0000-0000-0000-000400000003"), new Guid("00000000-0000-0000-0000-000000002004"), 1749979200L },
                    { new Guid("00000000-0000-0000-0000-000400000004"), new Guid("00000000-0000-0000-0000-000000002004"), 1749936000L },
                    { new Guid("00000000-0000-0000-0000-000400000005"), new Guid("00000000-0000-0000-0000-000000002004"), 1749892800L },
                    { new Guid("00000000-0000-0000-0000-000400000006"), new Guid("00000000-0000-0000-0000-000000002004"), 1749849600L },
                    { new Guid("00000000-0000-0000-0000-000400000007"), new Guid("00000000-0000-0000-0000-000000002004"), 1749806400L },
                    { new Guid("00000000-0000-0000-0000-000400000008"), new Guid("00000000-0000-0000-0000-000000002004"), 1749763200L },
                    { new Guid("00000000-0000-0000-0000-000400000009"), new Guid("00000000-0000-0000-0000-000000002004"), 1749720000L },
                    { new Guid("00000000-0000-0000-0000-000500000000"), new Guid("00000000-0000-0000-0000-000000002005"), 1749676800L },
                    { new Guid("00000000-0000-0000-0000-000500000001"), new Guid("00000000-0000-0000-0000-000000002005"), 1749633600L },
                    { new Guid("00000000-0000-0000-0000-000500000002"), new Guid("00000000-0000-0000-0000-000000002005"), 1749590400L },
                    { new Guid("00000000-0000-0000-0000-000500000003"), new Guid("00000000-0000-0000-0000-000000002005"), 1749547200L },
                    { new Guid("00000000-0000-0000-0000-000500000004"), new Guid("00000000-0000-0000-0000-000000002005"), 1749504000L },
                    { new Guid("00000000-0000-0000-0000-000500000005"), new Guid("00000000-0000-0000-0000-000000002005"), 1749460800L },
                    { new Guid("00000000-0000-0000-0000-000500000006"), new Guid("00000000-0000-0000-0000-000000002005"), 1749417600L },
                    { new Guid("00000000-0000-0000-0000-000500000007"), new Guid("00000000-0000-0000-0000-000000002005"), 1749374400L },
                    { new Guid("00000000-0000-0000-0000-000500000008"), new Guid("00000000-0000-0000-0000-000000002005"), 1749331200L },
                    { new Guid("00000000-0000-0000-0000-000500000009"), new Guid("00000000-0000-0000-0000-000000002005"), 1749288000L }
                });

            migrationBuilder.InsertData(
                table: "CustomerPaymentMethods",
                columns: new[] { "Id", "CardHolderName", "CardType", "CustomerId", "ExpMonth", "ExpYear", "Last4Number", "Primary" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000005001"), "Alice Walker", "VISA", new Guid("00000000-0000-0000-0000-000000002001"), "12", "2027", "4000", true },
                    { new Guid("00000000-0000-0000-0000-000000005002"), "Bob Smith", "MASTER", new Guid("00000000-0000-0000-0000-000000002002"), "12", "2027", "4001", true },
                    { new Guid("00000000-0000-0000-0000-000000005003"), "Carol Jones", "VISA", new Guid("00000000-0000-0000-0000-000000002003"), "12", "2027", "4002", true },
                    { new Guid("00000000-0000-0000-0000-000000005004"), "David Brown", "MASTER", new Guid("00000000-0000-0000-0000-000000002004"), "12", "2027", "4003", true },
                    { new Guid("00000000-0000-0000-0000-000000005005"), "Eve Davis", "VISA", new Guid("00000000-0000-0000-0000-000000002005"), "12", "2027", "4004", true }
                });

            migrationBuilder.InsertData(
                table: "CustomerSubscriptions",
                columns: new[] { "Id", "Amount", "Billing", "CustomerId", "NextPaymentDate", "Plan", "Status" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000006001"), 29m, "monthly", new Guid("00000000-0000-0000-0000-000000002001"), 1753996800L, "Starter", "active" },
                    { new Guid("00000000-0000-0000-0000-000000006002"), 79m, "monthly", new Guid("00000000-0000-0000-0000-000000002002"), 1753996800L, "Pro", "active" },
                    { new Guid("00000000-0000-0000-0000-000000006003"), 29m, "monthly", new Guid("00000000-0000-0000-0000-000000002003"), 1753996800L, "Starter", "active" },
                    { new Guid("00000000-0000-0000-0000-000000006004"), 79m, "monthly", new Guid("00000000-0000-0000-0000-000000002004"), 1753996800L, "Pro", "active" },
                    { new Guid("00000000-0000-0000-0000-000000006005"), 29m, "monthly", new Guid("00000000-0000-0000-0000-000000002005"), 1753996800L, "Starter", "active" }
                });

            migrationBuilder.InsertData(
                table: "UserActivityEvents",
                columns: new[] { "Id", "Assignee", "Comment", "DateTime", "Files", "GroupId", "Status", "Tags", "Ticket", "Type", "UserImg", "UserName" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000300000"), null, null, 1751404800L, null, new Guid("00000000-0000-0000-0000-000000003000"), 0, null, "TICKET-1", "UPDATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000301000"), null, null, 1751318400L, null, new Guid("00000000-0000-0000-0000-000000003001"), 0, null, "TICKET-2", "COMMENT", null, null },
                    { new Guid("00000000-0000-0000-0000-000000301001"), null, "Comment on group 2", 1751322000L, null, new Guid("00000000-0000-0000-0000-000000003001"), 1, null, null, "COMMENT-MENTION", null, null },
                    { new Guid("00000000-0000-0000-0000-000000302000"), null, null, 1751232000L, null, new Guid("00000000-0000-0000-0000-000000003002"), 0, null, "TICKET-3", "COMMENT-MENTION", null, null },
                    { new Guid("00000000-0000-0000-0000-000000302001"), null, "Comment on group 3", 1751235600L, null, new Guid("00000000-0000-0000-0000-000000003002"), 1, null, null, "ASSIGN-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000302002"), null, null, 1751239200L, null, new Guid("00000000-0000-0000-0000-000000003002"), 0, null, "TICKET-3", "ADD-TAGS-TO-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000303000"), null, null, 1751145600L, null, new Guid("00000000-0000-0000-0000-000000003003"), 0, null, "TICKET-4", "ASSIGN-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000304000"), null, null, 1751059200L, null, new Guid("00000000-0000-0000-0000-000000003004"), 0, null, "TICKET-5", "ADD-TAGS-TO-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000304001"), null, "Comment on group 5", 1751062800L, null, new Guid("00000000-0000-0000-0000-000000003004"), 1, null, null, "CREATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000305000"), null, null, 1750972800L, null, new Guid("00000000-0000-0000-0000-000000003005"), 0, null, "TICKET-6", "CREATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000305001"), null, "Comment on group 6", 1750976400L, null, new Guid("00000000-0000-0000-0000-000000003005"), 1, null, null, "UPDATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000305002"), null, null, 1750980000L, null, new Guid("00000000-0000-0000-0000-000000003005"), 0, null, "TICKET-6", "COMMENT", null, null },
                    { new Guid("00000000-0000-0000-0000-000000306000"), null, null, 1750886400L, null, new Guid("00000000-0000-0000-0000-000000003006"), 0, null, "TICKET-7", "UPDATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000307000"), null, null, 1750800000L, null, new Guid("00000000-0000-0000-0000-000000003007"), 0, null, "TICKET-8", "COMMENT", null, null },
                    { new Guid("00000000-0000-0000-0000-000000307001"), null, "Comment on group 8", 1750803600L, null, new Guid("00000000-0000-0000-0000-000000003007"), 1, null, null, "COMMENT-MENTION", null, null },
                    { new Guid("00000000-0000-0000-0000-000000308000"), null, null, 1750713600L, null, new Guid("00000000-0000-0000-0000-000000003008"), 0, null, "TICKET-9", "COMMENT-MENTION", null, null },
                    { new Guid("00000000-0000-0000-0000-000000308001"), null, "Comment on group 9", 1750717200L, null, new Guid("00000000-0000-0000-0000-000000003008"), 1, null, null, "ASSIGN-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000308002"), null, null, 1750720800L, null, new Guid("00000000-0000-0000-0000-000000003008"), 0, null, "TICKET-9", "ADD-TAGS-TO-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000309000"), null, null, 1750627200L, null, new Guid("00000000-0000-0000-0000-000000003009"), 0, null, "TICKET-10", "ASSIGN-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000310000"), null, null, 1750540800L, null, new Guid("00000000-0000-0000-0000-000000003010"), 0, null, "TICKET-11", "ADD-TAGS-TO-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000310001"), null, "Comment on group 11", 1750544400L, null, new Guid("00000000-0000-0000-0000-000000003010"), 1, null, null, "CREATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000311000"), null, null, 1750454400L, null, new Guid("00000000-0000-0000-0000-000000003011"), 0, null, "TICKET-12", "CREATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000311001"), null, "Comment on group 12", 1750458000L, null, new Guid("00000000-0000-0000-0000-000000003011"), 1, null, null, "UPDATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000311002"), null, null, 1750461600L, null, new Guid("00000000-0000-0000-0000-000000003011"), 0, null, "TICKET-12", "COMMENT", null, null },
                    { new Guid("00000000-0000-0000-0000-000000312000"), null, null, 1750368000L, null, new Guid("00000000-0000-0000-0000-000000003012"), 0, null, "TICKET-13", "UPDATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000313000"), null, null, 1750281600L, null, new Guid("00000000-0000-0000-0000-000000003013"), 0, null, "TICKET-14", "COMMENT", null, null },
                    { new Guid("00000000-0000-0000-0000-000000313001"), null, "Comment on group 14", 1750285200L, null, new Guid("00000000-0000-0000-0000-000000003013"), 1, null, null, "COMMENT-MENTION", null, null },
                    { new Guid("00000000-0000-0000-0000-000000314000"), null, null, 1750195200L, null, new Guid("00000000-0000-0000-0000-000000003014"), 0, null, "TICKET-15", "COMMENT-MENTION", null, null },
                    { new Guid("00000000-0000-0000-0000-000000314001"), null, "Comment on group 15", 1750198800L, null, new Guid("00000000-0000-0000-0000-000000003014"), 1, null, null, "ASSIGN-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000314002"), null, null, 1750202400L, null, new Guid("00000000-0000-0000-0000-000000003014"), 0, null, "TICKET-15", "ADD-TAGS-TO-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000315000"), null, null, 1750108800L, null, new Guid("00000000-0000-0000-0000-000000003015"), 0, null, "TICKET-16", "ASSIGN-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000316000"), null, null, 1750022400L, null, new Guid("00000000-0000-0000-0000-000000003016"), 0, null, "TICKET-17", "ADD-TAGS-TO-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000316001"), null, "Comment on group 17", 1750026000L, null, new Guid("00000000-0000-0000-0000-000000003016"), 1, null, null, "CREATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000317000"), null, null, 1749936000L, null, new Guid("00000000-0000-0000-0000-000000003017"), 0, null, "TICKET-18", "CREATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000317001"), null, "Comment on group 18", 1749939600L, null, new Guid("00000000-0000-0000-0000-000000003017"), 1, null, null, "UPDATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000317002"), null, null, 1749943200L, null, new Guid("00000000-0000-0000-0000-000000003017"), 0, null, "TICKET-18", "COMMENT", null, null },
                    { new Guid("00000000-0000-0000-0000-000000318000"), null, null, 1749849600L, null, new Guid("00000000-0000-0000-0000-000000003018"), 0, null, "TICKET-19", "UPDATE-TICKET", null, null },
                    { new Guid("00000000-0000-0000-0000-000000319000"), null, null, 1749763200L, null, new Guid("00000000-0000-0000-0000-000000003019"), 0, null, "TICKET-20", "COMMENT", null, null },
                    { new Guid("00000000-0000-0000-0000-000000319001"), null, "Comment on group 20", 1749766800L, null, new Guid("00000000-0000-0000-0000-000000003019"), 1, null, null, "COMMENT-MENTION", null, null }
                });

            migrationBuilder.InsertData(
                table: "CustomerActivityEvents",
                columns: new[] { "Id", "DateTime", "Description", "GroupId", "Type" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0001-000000000000"), 1751406600L, "Customer activity event 1", new Guid("00000000-0000-0000-0000-000100000000"), "PAYMENT" },
                    { new Guid("00000000-0000-0000-0001-000100000000"), 1751363400L, "Customer activity event 2", new Guid("00000000-0000-0000-0000-000100000001"), "PRODUCT-VIEW" },
                    { new Guid("00000000-0000-0000-0001-000200000000"), 1751320200L, "Customer activity event 3", new Guid("00000000-0000-0000-0000-000100000002"), "SUPPORT-TICKET" },
                    { new Guid("00000000-0000-0000-0001-000300000000"), 1751277000L, "Customer activity event 4", new Guid("00000000-0000-0000-0000-000100000003"), "TICKET-IN-PROGRESS" },
                    { new Guid("00000000-0000-0000-0001-000400000000"), 1751233800L, "Customer activity event 5", new Guid("00000000-0000-0000-0000-000100000004"), "PRODUCT-UPDATE" },
                    { new Guid("00000000-0000-0000-0001-000500000000"), 1751190600L, "Customer activity event 6", new Guid("00000000-0000-0000-0000-000100000005"), "PAYMENT" },
                    { new Guid("00000000-0000-0000-0001-000600000000"), 1751147400L, "Customer activity event 7", new Guid("00000000-0000-0000-0000-000100000006"), "PRODUCT-VIEW" },
                    { new Guid("00000000-0000-0000-0001-000700000000"), 1751104200L, "Customer activity event 8", new Guid("00000000-0000-0000-0000-000100000007"), "SUPPORT-TICKET" },
                    { new Guid("00000000-0000-0000-0001-000800000000"), 1751061000L, "Customer activity event 9", new Guid("00000000-0000-0000-0000-000100000008"), "TICKET-IN-PROGRESS" },
                    { new Guid("00000000-0000-0000-0001-000900000000"), 1751017800L, "Customer activity event 10", new Guid("00000000-0000-0000-0000-000100000009"), "PRODUCT-UPDATE" },
                    { new Guid("00000000-0000-0000-0002-000000000000"), 1750974600L, "Customer activity event 1", new Guid("00000000-0000-0000-0000-000200000000"), "PRODUCT-VIEW" },
                    { new Guid("00000000-0000-0000-0002-000100000000"), 1750931400L, "Customer activity event 2", new Guid("00000000-0000-0000-0000-000200000001"), "SUPPORT-TICKET" },
                    { new Guid("00000000-0000-0000-0002-000200000000"), 1750888200L, "Customer activity event 3", new Guid("00000000-0000-0000-0000-000200000002"), "TICKET-IN-PROGRESS" },
                    { new Guid("00000000-0000-0000-0002-000300000000"), 1750845000L, "Customer activity event 4", new Guid("00000000-0000-0000-0000-000200000003"), "PRODUCT-UPDATE" },
                    { new Guid("00000000-0000-0000-0002-000400000000"), 1750801800L, "Customer activity event 5", new Guid("00000000-0000-0000-0000-000200000004"), "PAYMENT" },
                    { new Guid("00000000-0000-0000-0002-000500000000"), 1750758600L, "Customer activity event 6", new Guid("00000000-0000-0000-0000-000200000005"), "PRODUCT-VIEW" },
                    { new Guid("00000000-0000-0000-0002-000600000000"), 1750715400L, "Customer activity event 7", new Guid("00000000-0000-0000-0000-000200000006"), "SUPPORT-TICKET" },
                    { new Guid("00000000-0000-0000-0002-000700000000"), 1750672200L, "Customer activity event 8", new Guid("00000000-0000-0000-0000-000200000007"), "TICKET-IN-PROGRESS" },
                    { new Guid("00000000-0000-0000-0002-000800000000"), 1750629000L, "Customer activity event 9", new Guid("00000000-0000-0000-0000-000200000008"), "PRODUCT-UPDATE" },
                    { new Guid("00000000-0000-0000-0002-000900000000"), 1750585800L, "Customer activity event 10", new Guid("00000000-0000-0000-0000-000200000009"), "PAYMENT" },
                    { new Guid("00000000-0000-0000-0003-000000000000"), 1750542600L, "Customer activity event 1", new Guid("00000000-0000-0000-0000-000300000000"), "SUPPORT-TICKET" },
                    { new Guid("00000000-0000-0000-0003-000100000000"), 1750499400L, "Customer activity event 2", new Guid("00000000-0000-0000-0000-000300000001"), "TICKET-IN-PROGRESS" },
                    { new Guid("00000000-0000-0000-0003-000200000000"), 1750456200L, "Customer activity event 3", new Guid("00000000-0000-0000-0000-000300000002"), "PRODUCT-UPDATE" },
                    { new Guid("00000000-0000-0000-0003-000300000000"), 1750413000L, "Customer activity event 4", new Guid("00000000-0000-0000-0000-000300000003"), "PAYMENT" },
                    { new Guid("00000000-0000-0000-0003-000400000000"), 1750369800L, "Customer activity event 5", new Guid("00000000-0000-0000-0000-000300000004"), "PRODUCT-VIEW" },
                    { new Guid("00000000-0000-0000-0003-000500000000"), 1750326600L, "Customer activity event 6", new Guid("00000000-0000-0000-0000-000300000005"), "SUPPORT-TICKET" },
                    { new Guid("00000000-0000-0000-0003-000600000000"), 1750283400L, "Customer activity event 7", new Guid("00000000-0000-0000-0000-000300000006"), "TICKET-IN-PROGRESS" },
                    { new Guid("00000000-0000-0000-0003-000700000000"), 1750240200L, "Customer activity event 8", new Guid("00000000-0000-0000-0000-000300000007"), "PRODUCT-UPDATE" },
                    { new Guid("00000000-0000-0000-0003-000800000000"), 1750197000L, "Customer activity event 9", new Guid("00000000-0000-0000-0000-000300000008"), "PAYMENT" },
                    { new Guid("00000000-0000-0000-0003-000900000000"), 1750153800L, "Customer activity event 10", new Guid("00000000-0000-0000-0000-000300000009"), "PRODUCT-VIEW" },
                    { new Guid("00000000-0000-0000-0004-000000000000"), 1750110600L, "Customer activity event 1", new Guid("00000000-0000-0000-0000-000400000000"), "TICKET-IN-PROGRESS" },
                    { new Guid("00000000-0000-0000-0004-000100000000"), 1750067400L, "Customer activity event 2", new Guid("00000000-0000-0000-0000-000400000001"), "PRODUCT-UPDATE" },
                    { new Guid("00000000-0000-0000-0004-000200000000"), 1750024200L, "Customer activity event 3", new Guid("00000000-0000-0000-0000-000400000002"), "PAYMENT" },
                    { new Guid("00000000-0000-0000-0004-000300000000"), 1749981000L, "Customer activity event 4", new Guid("00000000-0000-0000-0000-000400000003"), "PRODUCT-VIEW" },
                    { new Guid("00000000-0000-0000-0004-000400000000"), 1749937800L, "Customer activity event 5", new Guid("00000000-0000-0000-0000-000400000004"), "SUPPORT-TICKET" },
                    { new Guid("00000000-0000-0000-0004-000500000000"), 1749894600L, "Customer activity event 6", new Guid("00000000-0000-0000-0000-000400000005"), "TICKET-IN-PROGRESS" },
                    { new Guid("00000000-0000-0000-0004-000600000000"), 1749851400L, "Customer activity event 7", new Guid("00000000-0000-0000-0000-000400000006"), "PRODUCT-UPDATE" },
                    { new Guid("00000000-0000-0000-0004-000700000000"), 1749808200L, "Customer activity event 8", new Guid("00000000-0000-0000-0000-000400000007"), "PAYMENT" },
                    { new Guid("00000000-0000-0000-0004-000800000000"), 1749765000L, "Customer activity event 9", new Guid("00000000-0000-0000-0000-000400000008"), "PRODUCT-VIEW" },
                    { new Guid("00000000-0000-0000-0004-000900000000"), 1749721800L, "Customer activity event 10", new Guid("00000000-0000-0000-0000-000400000009"), "SUPPORT-TICKET" },
                    { new Guid("00000000-0000-0000-0005-000000000000"), 1749678600L, "Customer activity event 1", new Guid("00000000-0000-0000-0000-000500000000"), "PRODUCT-UPDATE" },
                    { new Guid("00000000-0000-0000-0005-000100000000"), 1749635400L, "Customer activity event 2", new Guid("00000000-0000-0000-0000-000500000001"), "PAYMENT" },
                    { new Guid("00000000-0000-0000-0005-000200000000"), 1749592200L, "Customer activity event 3", new Guid("00000000-0000-0000-0000-000500000002"), "PRODUCT-VIEW" },
                    { new Guid("00000000-0000-0000-0005-000300000000"), 1749549000L, "Customer activity event 4", new Guid("00000000-0000-0000-0000-000500000003"), "SUPPORT-TICKET" },
                    { new Guid("00000000-0000-0000-0005-000400000000"), 1749505800L, "Customer activity event 5", new Guid("00000000-0000-0000-0000-000500000004"), "TICKET-IN-PROGRESS" },
                    { new Guid("00000000-0000-0000-0005-000500000000"), 1749462600L, "Customer activity event 6", new Guid("00000000-0000-0000-0000-000500000005"), "PRODUCT-UPDATE" },
                    { new Guid("00000000-0000-0000-0005-000600000000"), 1749419400L, "Customer activity event 7", new Guid("00000000-0000-0000-0000-000500000006"), "PAYMENT" },
                    { new Guid("00000000-0000-0000-0005-000700000000"), 1749376200L, "Customer activity event 8", new Guid("00000000-0000-0000-0000-000500000007"), "PRODUCT-VIEW" },
                    { new Guid("00000000-0000-0000-0005-000800000000"), 1749333000L, "Customer activity event 9", new Guid("00000000-0000-0000-0000-000500000008"), "SUPPORT-TICKET" },
                    { new Guid("00000000-0000-0000-0005-000900000000"), 1749289800L, "Customer activity event 10", new Guid("00000000-0000-0000-0000-000500000009"), "TICKET-IN-PROGRESS" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerActivityEvents_GroupId",
                table: "CustomerActivityEvents",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerActivityGroups_CustomerId_Date",
                table: "CustomerActivityGroups",
                columns: new[] { "CustomerId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerOrders_CustomerId",
                table: "CustomerOrders",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerPaymentMethods_CustomerId",
                table: "CustomerPaymentMethods",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Email",
                table: "Customers",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerSubscriptions_CustomerId",
                table: "CustomerSubscriptions",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_UserActivityEvents_GroupId",
                table: "UserActivityEvents",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_UserActivityGroups_UserId_Date",
                table: "UserActivityGroups",
                columns: new[] { "UserId", "Date" });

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerActivityEvents");

            migrationBuilder.DropTable(
                name: "CustomerOrders");

            migrationBuilder.DropTable(
                name: "CustomerPaymentMethods");

            migrationBuilder.DropTable(
                name: "CustomerSubscriptions");

            migrationBuilder.DropTable(
                name: "UserActivityEvents");

            migrationBuilder.DropTable(
                name: "UserIntegrations");

            migrationBuilder.DropTable(
                name: "CustomerActivityGroups");

            migrationBuilder.DropTable(
                name: "UserActivityGroups");

            migrationBuilder.DropTable(
                name: "Integrations");

            migrationBuilder.DropTable(
                name: "Customers");

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000099"));

            migrationBuilder.DropColumn(
                name: "DialCode",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "FirstName",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LastName",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Location",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "NotificationPreferences",
                table: "Users");
        }
    }
}
