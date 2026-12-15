using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nepremicnine_RGIS.Migrations
{
    /// <inheritdoc />
    public partial class LocenaOcenjevanja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BlokiraniUporabniki_Uporabniki_BlokerId",
                table: "BlokiraniUporabniki");

            migrationBuilder.DropForeignKey(
                name: "FK_BlokiraniUporabniki_Uporabniki_BlokiranId",
                table: "BlokiraniUporabniki");

            migrationBuilder.DropTable(
                name: "Ocene");

            migrationBuilder.CreateTable(
                name: "OceneNajemodajalcev",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AvtorId = table.Column<int>(type: "INTEGER", nullable: false),
                    OcenjeniUporabnikId = table.Column<int>(type: "INTEGER", nullable: true),
                    Zvezdice = table.Column<int>(type: "INTEGER", nullable: false),
                    DatumOcene = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OceneNajemodajalcev", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OceneNajemodajalcev_Uporabniki_AvtorId",
                        column: x => x.AvtorId,
                        principalTable: "Uporabniki",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OceneNajemodajalcev_Uporabniki_OcenjeniUporabnikId",
                        column: x => x.OcenjeniUporabnikId,
                        principalTable: "Uporabniki",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OceneOglasov",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AvtorId = table.Column<int>(type: "INTEGER", nullable: false),
                    OglasId = table.Column<int>(type: "INTEGER", nullable: false),
                    Zvezdice = table.Column<int>(type: "INTEGER", nullable: false),
                    DatumOcene = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OceneOglasov", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OceneOglasov_Oglasi_OglasId",
                        column: x => x.OglasId,
                        principalTable: "Oglasi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OceneOglasov_Uporabniki_AvtorId",
                        column: x => x.AvtorId,
                        principalTable: "Uporabniki",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OceneNajemodajalcev_AvtorId_OcenjeniUporabnikId",
                table: "OceneNajemodajalcev",
                columns: new[] { "AvtorId", "OcenjeniUporabnikId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OceneNajemodajalcev_OcenjeniUporabnikId",
                table: "OceneNajemodajalcev",
                column: "OcenjeniUporabnikId");

            migrationBuilder.CreateIndex(
                name: "IX_OceneOglasov_AvtorId_OglasId",
                table: "OceneOglasov",
                columns: new[] { "AvtorId", "OglasId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OceneOglasov_OglasId",
                table: "OceneOglasov",
                column: "OglasId");

            migrationBuilder.AddForeignKey(
                name: "FK_BlokiraniUporabniki_Uporabniki_BlokerId",
                table: "BlokiraniUporabniki",
                column: "BlokerId",
                principalTable: "Uporabniki",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BlokiraniUporabniki_Uporabniki_BlokiranId",
                table: "BlokiraniUporabniki",
                column: "BlokiranId",
                principalTable: "Uporabniki",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BlokiraniUporabniki_Uporabniki_BlokerId",
                table: "BlokiraniUporabniki");

            migrationBuilder.DropForeignKey(
                name: "FK_BlokiraniUporabniki_Uporabniki_BlokiranId",
                table: "BlokiraniUporabniki");

            migrationBuilder.DropTable(
                name: "OceneNajemodajalcev");

            migrationBuilder.DropTable(
                name: "OceneOglasov");

            migrationBuilder.CreateTable(
                name: "Ocene",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AvtorId = table.Column<int>(type: "INTEGER", nullable: false),
                    OcenjeniUporabnikId = table.Column<int>(type: "INTEGER", nullable: true),
                    OglasId = table.Column<int>(type: "INTEGER", nullable: true),
                    DatumOcene = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Zvezdice = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ocene", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ocene_Oglasi_OglasId",
                        column: x => x.OglasId,
                        principalTable: "Oglasi",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Ocene_Uporabniki_AvtorId",
                        column: x => x.AvtorId,
                        principalTable: "Uporabniki",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ocene_Uporabniki_OcenjeniUporabnikId",
                        column: x => x.OcenjeniUporabnikId,
                        principalTable: "Uporabniki",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ocene_AvtorId",
                table: "Ocene",
                column: "AvtorId");

            migrationBuilder.CreateIndex(
                name: "IX_Ocene_OcenjeniUporabnikId",
                table: "Ocene",
                column: "OcenjeniUporabnikId");

            migrationBuilder.CreateIndex(
                name: "IX_Ocene_OglasId",
                table: "Ocene",
                column: "OglasId");

            migrationBuilder.AddForeignKey(
                name: "FK_BlokiraniUporabniki_Uporabniki_BlokerId",
                table: "BlokiraniUporabniki",
                column: "BlokerId",
                principalTable: "Uporabniki",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BlokiraniUporabniki_Uporabniki_BlokiranId",
                table: "BlokiraniUporabniki",
                column: "BlokiranId",
                principalTable: "Uporabniki",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
