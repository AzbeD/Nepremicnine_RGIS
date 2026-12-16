using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nepremicnine_RGIS.Migrations
{
    /// <inheritdoc />
    public partial class ZgodovinaIskanjMigracija : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ZgodovinaIskanj",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UporabnikId = table.Column<int>(type: "INTEGER", nullable: false),
                    Lokacija = table.Column<string>(type: "TEXT", nullable: true),
                    MinCena = table.Column<decimal>(type: "TEXT", nullable: true),
                    MaxCena = table.Column<decimal>(type: "TEXT", nullable: true),
                    MinKvadratura = table.Column<double>(type: "REAL", nullable: true),
                    MaxKvadratura = table.Column<double>(type: "REAL", nullable: true),
                    SteviloSob = table.Column<int>(type: "INTEGER", nullable: true),
                    Tip = table.Column<int>(type: "INTEGER", nullable: true),
                    DatumIskanja = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZgodovinaIskanj", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ZgodovinaIskanj_Uporabniki_UporabnikId",
                        column: x => x.UporabnikId,
                        principalTable: "Uporabniki",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ZgodovinaIskanj_UporabnikId",
                table: "ZgodovinaIskanj",
                column: "UporabnikId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ZgodovinaIskanj");
        }
    }
}
