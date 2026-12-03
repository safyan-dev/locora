using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Locora.Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStoreReferentialIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddForeignKey(
                name: "FK_categories_owned_stores_StoreId",
                table: "categories",
                column: "StoreId",
                principalTable: "owned_stores",
                principalColumn: "StoreId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_products_owned_stores_StoreId",
                table: "products",
                column: "StoreId",
                principalTable: "owned_stores",
                principalColumn: "StoreId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_categories_owned_stores_StoreId",
                table: "categories");

            migrationBuilder.DropForeignKey(
                name: "FK_products_owned_stores_StoreId",
                table: "products");
        }
    }
}
