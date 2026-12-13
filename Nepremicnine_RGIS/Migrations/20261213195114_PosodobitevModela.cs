using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nepremicnine_RGIS.Migrations
{
    /// <inheritdoc />
    public partial class PosodobitevModela : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Lokacija",
                table: "Uporabniki");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Lokacija",
                table: "Uporabniki",
                type: "TEXT",
                nullable: true);
        }
    }
}
