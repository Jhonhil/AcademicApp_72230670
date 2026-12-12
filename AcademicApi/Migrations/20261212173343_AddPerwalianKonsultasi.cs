using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcademicApi.Migrations
{
    /// <inheritdoc />
    public partial class AddPerwalianKonsultasi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JadwalKonsultasis",
                columns: table => new
                {
                    JadwalKonsultasiId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DosenId = table.Column<int>(type: "INTEGER", nullable: false),
                    Tanggal = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    JamMulai = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    JamSelesai = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    Metode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Lokasi = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Keterangan = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    StatusJadwal = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JadwalKonsultasis", x => x.JadwalKonsultasiId);
                    table.ForeignKey(
                        name: "FK_JadwalKonsultasis_Dosens_DosenId",
                        column: x => x.DosenId,
                        principalTable: "Dosens",
                        principalColumn: "DosenId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Konsultasis",
                columns: table => new
                {
                    KonsultasiId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    JadwalKonsultasiId = table.Column<int>(type: "INTEGER", nullable: false),
                    MahasiswaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Topik = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Deskripsi = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    TanggalPengajuan = table.Column<DateTime>(type: "TEXT", nullable: false),
                    StatusKonsultasi = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    AlasanPenolakan = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CatatanDosen = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    WaktuCheckIn = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LatitudeCheckIn = table.Column<double>(type: "REAL", nullable: true),
                    LongitudeCheckIn = table.Column<double>(type: "REAL", nullable: true),
                    AkurasiLokasi = table.Column<double>(type: "REAL", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Konsultasis", x => x.KonsultasiId);
                    table.ForeignKey(
                        name: "FK_Konsultasis_JadwalKonsultasis_JadwalKonsultasiId",
                        column: x => x.JadwalKonsultasiId,
                        principalTable: "JadwalKonsultasis",
                        principalColumn: "JadwalKonsultasiId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Konsultasis_Mahasiswas_MahasiswaId",
                        column: x => x.MahasiswaId,
                        principalTable: "Mahasiswas",
                        principalColumn: "MahasiswaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JadwalKonsultasis_DosenId",
                table: "JadwalKonsultasis",
                column: "DosenId");

            migrationBuilder.CreateIndex(
                name: "IX_Konsultasis_JadwalKonsultasiId",
                table: "Konsultasis",
                column: "JadwalKonsultasiId");

            migrationBuilder.CreateIndex(
                name: "IX_Konsultasis_MahasiswaId_JadwalKonsultasiId",
                table: "Konsultasis",
                columns: new[] { "MahasiswaId", "JadwalKonsultasiId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Konsultasis");

            migrationBuilder.DropTable(
                name: "JadwalKonsultasis");
        }
    }
}
