using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlantCalendar.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLastWateredAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastWateredAt",
                table: "Plants",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastWateredAt",
                table: "Plants");
        }
    }
}
