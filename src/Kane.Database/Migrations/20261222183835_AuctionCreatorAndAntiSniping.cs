using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kane.Database.Migrations
{
    /// <inheritdoc />
    public partial class AuctionCreatorAndAntiSniping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AntiSnipingExtensionSeconds",
                table: "Auctions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "AntiSnipingWindowSeconds",
                table: "Auctions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatorParticipantId",
                table: "Auctions",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Auctions_CreatorParticipantId",
                table: "Auctions",
                column: "CreatorParticipantId");

            migrationBuilder.AddForeignKey(
                name: "FK_Auctions_Participants_CreatorParticipantId",
                table: "Auctions",
                column: "CreatorParticipantId",
                principalTable: "Participants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Auctions_Participants_CreatorParticipantId",
                table: "Auctions");

            migrationBuilder.DropIndex(
                name: "IX_Auctions_CreatorParticipantId",
                table: "Auctions");

            migrationBuilder.DropColumn(
                name: "AntiSnipingExtensionSeconds",
                table: "Auctions");

            migrationBuilder.DropColumn(
                name: "AntiSnipingWindowSeconds",
                table: "Auctions");

            migrationBuilder.DropColumn(
                name: "CreatorParticipantId",
                table: "Auctions");
        }
    }
}
