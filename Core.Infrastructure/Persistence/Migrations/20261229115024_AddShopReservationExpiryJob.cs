using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229115024_AddShopReservationExpiryJob : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "JobDefinitions",
            columns: new[] { "Id", "CronExpression", "Description", "IsEnabled", "Key", "LogRetentionDays", "MaxLogLinesPerRun", "Name", "TimeZoneId" },
            values: new object[] { new Guid("00000000-0000-0000-0000-000000001975"), "*/5 * * * *", "Expire shop reservations whose valid time ran out, putting the stock and the points paid back", true, "ShopReservationExpiry", 7, 5000, "Shop reservation expiry", "UTC" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001975"));
    }
}
