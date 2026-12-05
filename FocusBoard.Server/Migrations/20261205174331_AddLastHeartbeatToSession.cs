using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusBoard.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddLastHeartbeatToSession : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastHeartbeatAt",
                table: "PomodoroSessions",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastHeartbeatAt",
                table: "PomodoroSessions");
        }
    }
}
