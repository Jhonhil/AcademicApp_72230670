using AcademicApi.Controllers;
using AcademicApi.Data;
using AcademicApi.DTOs;
using AcademicApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AcademicApi.Tests
{
    public class JadwalKonsultasiControllerTests
    {
        private static AcademicDbContext GetInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<AcademicDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new AcademicDbContext(options);
        }

        [Fact]
        public async Task T10_Create_ValidJadwal_ReturnsCreatedAndTersedia()
        {
            using var context = GetInMemoryDbContext();
            context.Dosens.Add(new Dosen { DosenId = 1, Nidn = "051111", NamaDosen = "Dr. Anita", Email = "anita@kampus.ac.id", Prodi = "SI" });
            await context.SaveChangesAsync();

            var controller = new JadwalKonsultasiController(context);
            var dto = new JadwalKonsultasiCreateUpdateDto
            {
                DosenId = 1,
                Tanggal = DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
                JamMulai = new TimeOnly(9, 0),
                JamSelesai = new TimeOnly(10, 0),
                Metode = "TatapMuka",
                Lokasi = "Ruang D201",
                Keterangan = "Konsultasi KRS"
            };

            var result = await controller.Create(dto);

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            var readDto = Assert.IsType<JadwalKonsultasiReadDto>(created.Value);
            Assert.Equal("Tersedia", readDto.StatusJadwal);
            Assert.Equal("Dr. Anita", readDto.NamaDosen);
        }

        [Fact]
        public async Task T11_Create_JamSelesaiBeforeJamMulai_ReturnsBadRequest()
        {
            using var context = GetInMemoryDbContext();
            context.Dosens.Add(new Dosen { DosenId = 1, Nidn = "051111", NamaDosen = "Dr. Anita", Email = "anita@kampus.ac.id", Prodi = "SI" });
            await context.SaveChangesAsync();

            var controller = new JadwalKonsultasiController(context);
            var dto = new JadwalKonsultasiCreateUpdateDto
            {
                DosenId = 1,
                Tanggal = DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
                JamMulai = new TimeOnly(10, 0),
                JamSelesai = new TimeOnly(9, 30),
                Metode = "TatapMuka",
                Lokasi = "Ruang D201"
            };

            var result = await controller.Create(dto);

            Assert.IsType<BadRequestObjectResult>(result.Result);
        }

        [Fact]
        public async Task Create_PastDate_ReturnsBadRequest()
        {
            using var context = GetInMemoryDbContext();
            context.Dosens.Add(new Dosen { DosenId = 1, Nidn = "051111", NamaDosen = "Dr. Anita", Email = "anita@kampus.ac.id", Prodi = "SI" });
            await context.SaveChangesAsync();

            var controller = new JadwalKonsultasiController(context);
            var dto = new JadwalKonsultasiCreateUpdateDto
            {
                DosenId = 1,
                Tanggal = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)),
                JamMulai = new TimeOnly(9, 0),
                JamSelesai = new TimeOnly(10, 0),
                Metode = "Online",
                Lokasi = "https://meet.google.com/abc"
            };

            var result = await controller.Create(dto);

            Assert.IsType<BadRequestObjectResult>(result.Result);
        }

        [Fact]
        public async Task Create_PastTimeToday_ReturnsBadRequest()
        {
            using var context = GetInMemoryDbContext();
            context.Dosens.Add(new Dosen { DosenId = 1, Nidn = "051111", NamaDosen = "Dr. Anita", Email = "anita@kampus.ac.id", Prodi = "SI" });
            await context.SaveChangesAsync();

            var now = DateTime.Now;
            if (now.Hour == 0 && now.Minute < 5)
            {
                // Lewati edge case tepat 00:00-00:04 agar tidak wrap ke hari sebelumnya
                return;
            }

            var pastStart = TimeOnly.FromDateTime(now.AddMinutes(-5));
            var futureEnd = pastStart.AddMinutes(30);
            if (futureEnd <= pastStart)
            {
                futureEnd = new TimeOnly(23, 59);
            }

            var controller = new JadwalKonsultasiController(context);
            var dto = new JadwalKonsultasiCreateUpdateDto
            {
                DosenId = 1,
                Tanggal = DateOnly.FromDateTime(now),
                JamMulai = pastStart,
                JamSelesai = futureEnd,
                Metode = "TatapMuka",
                Lokasi = "Ruang D201"
            };

            var result = await controller.Create(dto);

            Assert.IsType<BadRequestObjectResult>(result.Result);
        }

        [Fact]
        public async Task T12_GetTersediaByDosen_ReturnsOnlyThatDosenAvailableSchedules()
        {
            using var context = GetInMemoryDbContext();
            context.Dosens.AddRange(
                new Dosen { DosenId = 1, Nidn = "051111", NamaDosen = "Dr. Anita", Email = "anita@kampus.ac.id", Prodi = "SI" },
                new Dosen { DosenId = 2, Nidn = "052222", NamaDosen = "Budi Raharja", Email = "budi@kampus.ac.id", Prodi = "IF" }
            );
            var tomorrow = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
            context.JadwalKonsultasis.AddRange(
                new JadwalKonsultasi { JadwalKonsultasiId = 1, DosenId = 1, Tanggal = tomorrow, JamMulai = new TimeOnly(9, 0), JamSelesai = new TimeOnly(10, 0), Metode = "TatapMuka", Lokasi = "R1", StatusJadwal = "Tersedia" },
                new JadwalKonsultasi { JadwalKonsultasiId = 2, DosenId = 1, Tanggal = tomorrow, JamMulai = new TimeOnly(11, 0), JamSelesai = new TimeOnly(12, 0), Metode = "Online", Lokasi = "Meet", StatusJadwal = "Dipesan" },
                new JadwalKonsultasi { JadwalKonsultasiId = 3, DosenId = 2, Tanggal = tomorrow, JamMulai = new TimeOnly(9, 0), JamSelesai = new TimeOnly(10, 0), Metode = "TatapMuka", Lokasi = "R2", StatusJadwal = "Tersedia" }
            );
            await context.SaveChangesAsync();

            var controller = new JadwalKonsultasiController(context);
            var result = await controller.GetTersediaByDosen(1);

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var list = Assert.IsAssignableFrom<IEnumerable<JadwalKonsultasiReadDto>>(ok.Value);
            var item = Assert.Single(list);
            Assert.Equal(1, item.JadwalKonsultasiId);
            Assert.Equal(1, item.DosenId);
        }

        [Fact]
        public async Task Delete_UsedJadwal_ReturnsConflict()
        {
            using var context = GetInMemoryDbContext();
            context.Dosens.Add(new Dosen { DosenId = 1, Nidn = "051111", NamaDosen = "Dr. Anita", Email = "anita@kampus.ac.id", Prodi = "SI" });
            context.Mahasiswas.Add(new Mahasiswa { MahasiswaId = 1, Nim = "72230001", NamaMahasiswa = "Budi", Email = "b@s.ac.id", Angkatan = 2023, DosenId = 1 });
            var tomorrow = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
            context.JadwalKonsultasis.Add(new JadwalKonsultasi { JadwalKonsultasiId = 1, DosenId = 1, Tanggal = tomorrow, JamMulai = new TimeOnly(9, 0), JamSelesai = new TimeOnly(10, 0), Metode = "TatapMuka", Lokasi = "R1", StatusJadwal = "Dipesan" });
            context.Konsultasis.Add(new Konsultasi { KonsultasiId = 1, JadwalKonsultasiId = 1, MahasiswaId = 1, Topik = "KRS", Deskripsi = "Diskusi", StatusKonsultasi = "Diajukan" });
            await context.SaveChangesAsync();

            var controller = new JadwalKonsultasiController(context);
            var result = await controller.Delete(1);

            Assert.IsType<ConflictObjectResult>(result);
        }
    }
}
