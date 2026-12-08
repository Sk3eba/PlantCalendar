using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlantCalendar.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class StoreSpeciesNameOnPlant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Plants_Species_SpeciesId",
                table: "Plants");

            migrationBuilder.DropIndex(
                name: "IX_Plants_SpeciesId",
                table: "Plants");

            migrationBuilder.DropColumn(
                name: "SpeciesId",
                table: "Plants");

            migrationBuilder.AddColumn<string>(
                name: "SpeciesName",
                table: "Plants",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SpeciesName",
                table: "Plants");

            migrationBuilder.AddColumn<int>(
                name: "SpeciesId",
                table: "Plants",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Plants_SpeciesId",
                table: "Plants",
                column: "SpeciesId");

            migrationBuilder.AddForeignKey(
                name: "FK_Plants_Species_SpeciesId",
                table: "Plants",
                column: "SpeciesId",
                principalTable: "Species",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
