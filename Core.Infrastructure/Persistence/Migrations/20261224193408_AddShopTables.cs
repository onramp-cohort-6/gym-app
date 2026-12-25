using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224193408_AddShopTables : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "NextReservationNumber",
            table: "GymSettings",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.CreateTable(
            name: "ShopCategories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShopCategories", x => x.Id);
                table.ForeignKey(
                    name: "FK_ShopCategories_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ShopItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                MediaAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                PointsPrice = table.Column<int>(type: "integer", nullable: true),
                TrackStock = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                StockQuantity = table.Column<int>(type: "integer", nullable: true),
                MaxPerReservation = table.Column<int>(type: "integer", nullable: false, defaultValue: 3),
                ReservationValidHours = table.Column<int>(type: "integer", nullable: false, defaultValue: 48),
                MemberMayCancel = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShopItems", x => x.Id);
                table.CheckConstraint("CK_ShopItems_MaxPerReservation", "\"MaxPerReservation\" >= 1");
                table.CheckConstraint("CK_ShopItems_PointsPrice", "\"PointsPrice\" IS NULL OR \"PointsPrice\" > 0");
                table.CheckConstraint("CK_ShopItems_Price", "\"Price\" >= 0");
                table.CheckConstraint("CK_ShopItems_ReservationValidHours", "\"ReservationValidHours\" >= 1");
                table.CheckConstraint("CK_ShopItems_StockQuantity", "\"StockQuantity\" IS NULL OR \"StockQuantity\" >= 0");
                table.ForeignKey(
                    name: "FK_ShopItems_MediaAssets_MediaAssetId",
                    column: x => x.MediaAssetId,
                    principalTable: "MediaAssets",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ShopItems_ShopCategories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "ShopCategories",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ShopItems_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ShopReservations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                ReservationNumber = table.Column<int>(type: "integer", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Reserved"),
                PayWith = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                PointsSpent = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                SpendTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                ReservedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CollectedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                HandledByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                PaymentRecordId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShopReservations", x => x.Id);
                table.CheckConstraint("CK_ShopReservations_CounterSpendsNoPoints", "\"PayWith\" <> 'Counter' OR \"PointsSpent\" = 0");
                table.CheckConstraint("CK_ShopReservations_ExpiresAt", "\"ExpiresAt\" > \"ReservedAt\"");
                table.CheckConstraint("CK_ShopReservations_PointsSpent", "\"PointsSpent\" >= 0");
                table.CheckConstraint("CK_ShopReservations_Quantity", "\"Quantity\" >= 1");
                table.ForeignKey(
                    name: "FK_ShopReservations_PointTransactions_SpendTransactionId",
                    column: x => x.SpendTransactionId,
                    principalTable: "PointTransactions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ShopReservations_ShopItems_ItemId",
                    column: x => x.ItemId,
                    principalTable: "ShopItems",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ShopReservations_Users_HandledByUserId",
                    column: x => x.HandledByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ShopReservations_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ShopReservations_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ShopCategories_WorkspaceId_Name",
            table: "ShopCategories",
            columns: new[] { "WorkspaceId", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ShopItems_CategoryId",
            table: "ShopItems",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_ShopItems_MediaAssetId",
            table: "ShopItems",
            column: "MediaAssetId");

        migrationBuilder.CreateIndex(
            name: "IX_ShopItems_WorkspaceId_CategoryId",
            table: "ShopItems",
            columns: new[] { "WorkspaceId", "CategoryId" });

        migrationBuilder.CreateIndex(
            name: "IX_ShopReservations_HandledByUserId",
            table: "ShopReservations",
            column: "HandledByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_ShopReservations_ItemId",
            table: "ShopReservations",
            column: "ItemId");

        migrationBuilder.CreateIndex(
            name: "IX_ShopReservations_SpendTransactionId",
            table: "ShopReservations",
            column: "SpendTransactionId",
            unique: true,
            filter: "\"SpendTransactionId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ShopReservations_UserId",
            table: "ShopReservations",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_ShopReservations_WorkspaceId_ReservationNumber",
            table: "ShopReservations",
            columns: new[] { "WorkspaceId", "ReservationNumber" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ShopReservations_WorkspaceId_Status_ExpiresAt",
            table: "ShopReservations",
            columns: new[] { "WorkspaceId", "Status", "ExpiresAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ShopReservations_WorkspaceId_UserId_ReservedAt",
            table: "ShopReservations",
            columns: new[] { "WorkspaceId", "UserId", "ReservedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ShopReservations");

        migrationBuilder.DropTable(
            name: "ShopItems");

        migrationBuilder.DropTable(
            name: "ShopCategories");

        migrationBuilder.DropColumn(
            name: "NextReservationNumber",
            table: "GymSettings");
    }
}
