using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusBoard.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionPause : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PausedAt",
                table: "PomodoroSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TotalPausedSeconds",
                table: "PomodoroSessions",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PausedAt",
                table: "PomodoroSessions");

            migrationBuilder.DropColumn(
                name: "TotalPausedSeconds",
                table: "PomodoroSessions");
        }
    }
}
