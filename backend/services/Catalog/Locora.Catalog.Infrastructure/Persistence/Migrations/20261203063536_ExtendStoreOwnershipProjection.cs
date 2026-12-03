using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Locora.Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExtendStoreOwnershipProjection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsOpen",
                table: "owned_stores",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MerchantStatus",
                table: "owned_stores",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsOpen",
                table: "owned_stores");

            migrationBuilder.DropColumn(
                name: "MerchantStatus",
                table: "owned_stores");
        }
    }
}
