using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nepremicnine_RGIS.Migrations
{
    /// <inheritdoc />
    public partial class DodajShranjenaIskanja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "StevilоSob",
                table: "ShranjenaIskanja",
                newName: "SteviloSob");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "SteviloSob",
                table: "ShranjenaIskanja",
                newName: "StevilоSob");
        }
    }
}
