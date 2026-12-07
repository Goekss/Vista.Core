using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vista.Core.Migrations
{
    /// <inheritdoc />
    public partial class VikaAgentAktionen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Erinnerungen",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Beschreibung = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    FaelligAm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EmpfaengerEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    BenutzerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    IstErledigt = table.Column<bool>(type: "bit", nullable: false),
                    ErledigtAm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Fehler = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ErstelltAm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AktualisiertAm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IstGeloescht = table.Column<bool>(type: "bit", nullable: false),
                    MandantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Erinnerungen", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KanbanAufgaben",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjektId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Beschreibung = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Spalte = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    ZugewiesenAnId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FaelligAm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ErstelltAm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AktualisiertAm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IstGeloescht = table.Column<bool>(type: "bit", nullable: false),
                    MandantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KanbanAufgaben", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KanbanAufgaben_AspNetUsers_ZugewiesenAnId",
                        column: x => x.ZugewiesenAnId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_KanbanAufgaben_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Termine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Beschreibung = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    StartAm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DauerMinuten = table.Column<int>(type: "int", nullable: false),
                    Ort = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Teilnehmer = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    OrganisatorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ErstelltAm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AktualisiertAm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IstGeloescht = table.Column<bool>(type: "bit", nullable: false),
                    MandantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Termine", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VikaAktionen",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Typ = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Beschreibung = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ParameterJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    VorgeschlagenVon = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    VorgeschlagenAm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EntschiedenVon = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    EntschiedenAm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AusgefuehrtAm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ergebnis = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Fehler = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ErstelltAm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AktualisiertAm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IstGeloescht = table.Column<bool>(type: "bit", nullable: false),
                    MandantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VikaAktionen", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Erinnerung_Mandant_Geloescht",
                table: "Erinnerungen",
                columns: new[] { "MandantId", "IstGeloescht" });

            migrationBuilder.CreateIndex(
                name: "IX_Erinnerungen_MandantId_IstErledigt_FaelligAm",
                table: "Erinnerungen",
                columns: new[] { "MandantId", "IstErledigt", "FaelligAm" });

            migrationBuilder.CreateIndex(
                name: "IX_KanbanAufgabe_Mandant_Geloescht",
                table: "KanbanAufgaben",
                columns: new[] { "MandantId", "IstGeloescht" });

            migrationBuilder.CreateIndex(
                name: "IX_KanbanAufgaben_ProjektId_Spalte_Position",
                table: "KanbanAufgaben",
                columns: new[] { "ProjektId", "Spalte", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_KanbanAufgaben_ZugewiesenAnId",
                table: "KanbanAufgaben",
                column: "ZugewiesenAnId");

            migrationBuilder.CreateIndex(
                name: "IX_Termin_Mandant_Geloescht",
                table: "Termine",
                columns: new[] { "MandantId", "IstGeloescht" });

            migrationBuilder.CreateIndex(
                name: "IX_Termine_MandantId_StartAm",
                table: "Termine",
                columns: new[] { "MandantId", "StartAm" });

            migrationBuilder.CreateIndex(
                name: "IX_VikaAktion_Mandant_Geloescht",
                table: "VikaAktionen",
                columns: new[] { "MandantId", "IstGeloescht" });

            migrationBuilder.CreateIndex(
                name: "IX_VikaAktionen_MandantId_Status_VorgeschlagenAm",
                table: "VikaAktionen",
                columns: new[] { "MandantId", "Status", "VorgeschlagenAm" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Erinnerungen");

            migrationBuilder.DropTable(
                name: "KanbanAufgaben");

            migrationBuilder.DropTable(
                name: "Termine");

            migrationBuilder.DropTable(
                name: "VikaAktionen");
        }
    }
}
