using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kane.Database.Migrations
{
    /// <inheritdoc />
    public partial class AuctionValueChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_Bids_Amount",
                table: "Bids",
                sql: "[Amount] BETWEEN 1 AND 1000000000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Auctions_MinIncrement",
                table: "Auctions",
                sql: "[MinIncrement] BETWEEN 1 AND 1000000000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Auctions_StartingPrice",
                table: "Auctions",
                sql: "[StartingPrice] BETWEEN 1 AND 1000000000");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Bids_Amount",
                table: "Bids");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Auctions_MinIncrement",
                table: "Auctions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Auctions_StartingPrice",
                table: "Auctions");
        }
    }
}
