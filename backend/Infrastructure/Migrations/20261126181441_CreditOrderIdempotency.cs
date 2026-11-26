using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UrbanMart.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CreditOrderIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SalesOrder_OrganizationId",
                table: "SalesOrders");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitCost",
                table: "StockMovements",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddColumn<string>(
                name: "RequestHash",
                table: "SalesOrders",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "RequestId",
                table: "SalesOrders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrders_OrganizationId_RequestId",
                table: "SalesOrders",
                columns: new[] { "OrganizationId", "RequestId" },
                unique: true,
                filter: "[RequestId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SalesOrders_OrganizationId_RequestId",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "RequestHash",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "RequestId",
                table: "SalesOrders");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitCost",
                table: "StockMovements",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,6)",
                oldPrecision: 18,
                oldScale: 6);

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_OrganizationId",
                table: "SalesOrders",
                column: "OrganizationId");
        }
    }
}
