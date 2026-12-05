using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusBoard.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddShowCatToSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ShowCat",
                table: "UserSettings",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShowCat",
                table: "UserSettings");
        }
    }
}
