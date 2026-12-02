using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Locora.Order.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StoreAndProductProjections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // product_availability never existed in this database (snapshot drift from an
            // earlier migration cleanup), so there is nothing to drop.
            migrationBuilder.CreateTable(
                name: "catalog_products",
                columns: table => new
                {
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    StoreId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IsAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_products", x => x.ProductId);
                });

            migrationBuilder.CreateTable(
                name: "owned_stores",
                columns: table => new
                {
                    StoreId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_owned_stores", x => x.StoreId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_catalog_products_StoreId",
                table: "catalog_products",
                column: "StoreId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "catalog_products");

            migrationBuilder.DropTable(
                name: "owned_stores");
        }
    }
}
