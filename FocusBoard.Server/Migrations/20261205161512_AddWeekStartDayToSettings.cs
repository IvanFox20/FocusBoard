using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusBoard.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddWeekStartDayToSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WeekStartDay",
                table: "UserSettings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Monday");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WeekStartDay",
                table: "UserSettings");
        }
    }
}
