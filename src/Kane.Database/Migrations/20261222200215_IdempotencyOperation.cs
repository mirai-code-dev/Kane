using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kane.Database.Migrations
{
    /// <inheritdoc />
    public partial class IdempotencyOperation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Operation",
                table: "IdempotencyKeys",
                type: "varchar(100)",
                unicode: false,
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Operation",
                table: "IdempotencyKeys");
        }
    }
}
