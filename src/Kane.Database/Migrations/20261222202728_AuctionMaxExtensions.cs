using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kane.Database.Migrations
{
    /// <inheritdoc />
    public partial class AuctionMaxExtensions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ExtensionsUsed",
                table: "Auctions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "MaxExtensions",
                table: "Auctions",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExtensionsUsed",
                table: "Auctions");

            migrationBuilder.DropColumn(
                name: "MaxExtensions",
                table: "Auctions");
        }
    }
}
