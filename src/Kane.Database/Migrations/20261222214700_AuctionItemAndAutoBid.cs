using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kane.Database.Migrations
{
    /// <inheritdoc />
    public partial class AuctionItemAndAutoBid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Bids_AuctionId_Amount",
                table: "Bids");

            migrationBuilder.AddColumn<bool>(
                name: "IsAuto",
                table: "Bids",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Auctions",
                type: "varchar(20)",
                unicode: false,
                maxLength: 20,
                nullable: false,
                defaultValue: "Other");

            migrationBuilder.AddColumn<string>(
                name: "Condition",
                table: "Auctions",
                type: "varchar(20)",
                unicode: false,
                maxLength: 20,
                nullable: false,
                defaultValue: "Good");

            migrationBuilder.AddColumn<long>(
                name: "LeaderMaxBid",
                table: "Auctions",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bids_AuctionId_Amount",
                table: "Bids",
                columns: new[] { "AuctionId", "Amount" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bids_AuctionId_Amount",
                table: "Bids");

            migrationBuilder.DropColumn(
                name: "IsAuto",
                table: "Bids");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Auctions");

            migrationBuilder.DropColumn(
                name: "Condition",
                table: "Auctions");

            migrationBuilder.DropColumn(
                name: "LeaderMaxBid",
                table: "Auctions");

            migrationBuilder.CreateIndex(
                name: "UX_Bids_AuctionId_Amount",
                table: "Bids",
                columns: new[] { "AuctionId", "Amount" },
                unique: true);
        }
    }
}
