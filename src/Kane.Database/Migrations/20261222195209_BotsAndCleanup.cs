using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kane.Database.Migrations
{
    /// <inheritdoc />
    public partial class BotsAndCleanup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CreditEntries_Auctions_AuctionId",
                table: "CreditEntries");

            migrationBuilder.AddColumn<bool>(
                name: "IsBot",
                table: "Participants",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddForeignKey(
                name: "FK_CreditEntries_Auctions_AuctionId",
                table: "CreditEntries",
                column: "AuctionId",
                principalTable: "Auctions",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CreditEntries_Auctions_AuctionId",
                table: "CreditEntries");

            migrationBuilder.DropColumn(
                name: "IsBot",
                table: "Participants");

            migrationBuilder.AddForeignKey(
                name: "FK_CreditEntries_Auctions_AuctionId",
                table: "CreditEntries",
                column: "AuctionId",
                principalTable: "Auctions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
