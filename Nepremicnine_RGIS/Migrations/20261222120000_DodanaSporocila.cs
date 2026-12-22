using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nepremicnine_RGIS.Migrations
{
    /// <inheritdoc />
    public partial class DodanaSporocila : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Odgovor",
                table: "Povprasevanja");

            migrationBuilder.DropColumn(
                name: "Sporocilo",
                table: "Povprasevanja");

            migrationBuilder.AddColumn<bool>(
                name: "JeZaprto",
                table: "Povprasevanja",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Sporocila",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PovprasevanjeId = table.Column<int>(type: "INTEGER", nullable: false),
                    PosiljateljId = table.Column<int>(type: "INTEGER", nullable: false),
                    Vsebina = table.Column<string>(type: "TEXT", nullable: false),
                    Cas = table.Column<DateTime>(type: "TEXT", nullable: false),
                    JePrebrano = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sporocila", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sporocila_Povprasevanja_PovprasevanjeId",
                        column: x => x.PovprasevanjeId,
                        principalTable: "Povprasevanja",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Sporocila_Uporabniki_PosiljateljId",
                        column: x => x.PosiljateljId,
                        principalTable: "Uporabniki",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sporocila_PosiljateljId",
                table: "Sporocila",
                column: "PosiljateljId");

            migrationBuilder.CreateIndex(
                name: "IX_Sporocila_PovprasevanjeId",
                table: "Sporocila",
                column: "PovprasevanjeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Sporocila");

            migrationBuilder.DropColumn(
                name: "JeZaprto",
                table: "Povprasevanja");

            migrationBuilder.AddColumn<string>(
                name: "Odgovor",
                table: "Povprasevanja",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Sporocilo",
                table: "Povprasevanja",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }
    }
}
