using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Locora.Delivery.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnedOrderProjection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "owned_orders",
                columns: table => new
                {
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_owned_orders", x => x.OrderId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_owned_orders_CustomerId",
                table: "owned_orders",
                column: "CustomerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "owned_orders");
        }
    }
}
