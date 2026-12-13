using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusBoard.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddBellVolume : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BellVolume",
                table: "UserSettings",
                type: "int",
                nullable: false,
                defaultValue: 60);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BellVolume",
                table: "UserSettings");
        }
    }
}
