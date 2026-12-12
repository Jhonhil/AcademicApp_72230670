using AcademicApi.Controllers;
using AcademicApi.Data;
using AcademicApi.DTOs;
using AcademicApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AcademicApi.Tests
{
    public class KonsultasiControllerTests
    {
        private static AcademicDbContext GetInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<AcademicDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new AcademicDbContext(options);
        }

        private static async Task SeedBasicDataAsync(AcademicDbContext context)
        {
            context.Dosens.AddRange(
                new Dosen { DosenId = 1, Nidn = "051111", NamaDosen = "Dr. Anita", Email = "anita@kampus.ac.id", Prodi = "SI" },
                new Dosen { DosenId = 2, Nidn = "052222", NamaDosen = "Budi Raharja", Email = "budi@kampus.ac.id", Prodi = "IF" }
            );
            context.Mahasiswas.AddRange(
                new Mahasiswa { MahasiswaId = 1, Nim = "72230001", NamaMahasiswa = "Budi Santoso", Email = "budi@s.ac.id", Angkatan = 2023, DosenId = 1 },
                new Mahasiswa { MahasiswaId = 2, Nim = "72230002", NamaMahasiswa = "Siti Aminah", Email = "siti@s.ac.id", Angkatan = 2023, DosenId = 1 },
                new Mahasiswa { MahasiswaId = 3, Nim = "72220001", NamaMahasiswa = "Andi Wijaya", Email = "andi@s.ac.id", Angkatan = 2022, DosenId = 2 }
            );
            var tomorrow = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
            context.JadwalKonsultasis.AddRange(
                new JadwalKonsultasi
                {
                    JadwalKonsultasiId = 10,
                    DosenId = 1,
                    Tanggal = tomorrow,
                    JamMulai = new TimeOnly(9, 0),
                    JamSelesai = new TimeOnly(10, 0),
                    Metode = "TatapMuka",
                    Lokasi = "Ruang D201",
                    StatusJadwal = "Tersedia"
                },
                new JadwalKonsultasi
                {
                    JadwalKonsultasiId = 11,
                    DosenId = 2,
                    Tanggal = tomorrow,
                    JamMulai = new TimeOnly(10, 0),
                    JamSelesai = new TimeOnly(11, 0),
                    Metode = "Online",
                    Lokasi = "https://meet.google.com/xyz",
                    StatusJadwal = "Tersedia"
                }
            );
            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task T13_Create_ValidKonsultasi_SetsStatusDiajukanAndMarksJadwalDipesan()
        {
            using var context = GetInMemoryDbContext();
            await SeedBasicDataAsync(context);

            var controller = new KonsultasiController(context);
            var dto = new KonsultasiCreateDto
            {
                JadwalKonsultasiId = 10,
                MahasiswaId = 1,
                Topik = "Rencana KRS",
                Deskripsi = "Diskusi mata kuliah pilihan."
            };

            var result = await controller.Create(dto);

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            var model = Assert.IsType<KonsultasiReadDto>(created.Value);
            Assert.Equal("Diajukan", model.StatusKonsultasi);
            var jadwal = await context.JadwalKonsultasis.FindAsync(10);
            Assert.Equal("Dipesan", jadwal!.StatusJadwal);
        }

        [Fact]
        public async Task Create_JadwalNotBelongingToDosenWali_ReturnsBadRequest()
        {
            using var context = GetInMemoryDbContext();
            await SeedBasicDataAsync(context);

            var controller = new KonsultasiController(context);
            var dto = new KonsultasiCreateDto
            {
                JadwalKonsultasiId = 11, // Milik Dosen 2, sedangkan Mahasiswa 1 walinya Dosen 1
                MahasiswaId = 1,
                Topik = "KRS",
                Deskripsi = "Diskusi"
            };

            var result = await controller.Create(dto);

            Assert.IsType<BadRequestObjectResult>(result.Result);
        }

        [Fact]
        public async Task T14_TwoStudentsPickSameSchedule_SecondReturnsConflict()
        {
            using var context = GetInMemoryDbContext();
            await SeedBasicDataAsync(context);

            var controller = new KonsultasiController(context);
            var first = await controller.Create(new KonsultasiCreateDto
            {
                JadwalKonsultasiId = 10,
                MahasiswaId = 1,
                Topik = "Topik 1",
                Deskripsi = "Deskripsi 1"
            });
            Assert.IsType<CreatedAtActionResult>(first.Result);

            var second = await controller.Create(new KonsultasiCreateDto
            {
                JadwalKonsultasiId = 10,
                MahasiswaId = 2,
                Topik = "Topik 2",
                Deskripsi = "Deskripsi 2"
            });

            Assert.IsType<ConflictObjectResult>(second.Result);
        }

        [Fact]
        public async Task T15_Setujui_ValidDiajukan_ChangesStatusToDisetujui()
        {
            using var context = GetInMemoryDbContext();
            await SeedBasicDataAsync(context);

            var controller = new KonsultasiController(context);
            var created = (CreatedAtActionResult)(await controller.Create(new KonsultasiCreateDto
            {
                JadwalKonsultasiId = 10,
                MahasiswaId = 1,
                Topik = "KRS",
                Deskripsi = "Diskusi SKS"
            })).Result!;
            var id = ((KonsultasiReadDto)created.Value!).KonsultasiId;

            var approveResult = await controller.Setujui(id, new KonsultasiSetujuiDto { DosenId = 1 });

            var ok = Assert.IsType<OkObjectResult>(approveResult.Result);
            var dto = Assert.IsType<KonsultasiReadDto>(ok.Value);
            Assert.Equal("Disetujui", dto.StatusKonsultasi);
        }

        [Fact]
        public async Task T16_Tolak_WithoutReason_ReturnsBadRequest()
        {
            using var context = GetInMemoryDbContext();
            await SeedBasicDataAsync(context);

            var controller = new KonsultasiController(context);
            var created = (CreatedAtActionResult)(await controller.Create(new KonsultasiCreateDto
            {
                JadwalKonsultasiId = 10,
                MahasiswaId = 1,
                Topik = "KRS",
                Deskripsi = "Diskusi SKS"
            })).Result!;
            var id = ((KonsultasiReadDto)created.Value!).KonsultasiId;

            var rejectResult = await controller.Tolak(id, new KonsultasiTolakDto { DosenId = 1, AlasanPenolakan = "   " });

            Assert.IsType<BadRequestObjectResult>(rejectResult.Result);
        }

        [Fact]
        public async Task T17_Selesaikan_ApprovedKonsultasi_SavesNotesAndSetsSelesai()
        {
            using var context = GetInMemoryDbContext();
            await SeedBasicDataAsync(context);

            var controller = new KonsultasiController(context);
            var created = (CreatedAtActionResult)(await controller.Create(new KonsultasiCreateDto
            {
                JadwalKonsultasiId = 10,
                MahasiswaId = 1,
                Topik = "KRS",
                Deskripsi = "Diskusi SKS"
            })).Result!;
            var id = ((KonsultasiReadDto)created.Value!).KonsultasiId;

            await controller.Setujui(id, new KonsultasiSetujuiDto { DosenId = 1 });
            var completeResult = await controller.Selesaikan(id, new KonsultasiSelesaikanDto
            {
                DosenId = 1,
                CatatanDosen = "Disetujui mengambil 22 SKS dan fokus skripsi."
            });

            var ok = Assert.IsType<OkObjectResult>(completeResult.Result);
            var dto = Assert.IsType<KonsultasiReadDto>(ok.Value);
            Assert.Equal("Selesai", dto.StatusKonsultasi);
            Assert.Equal("Disetujui mengambil 22 SKS dan fokus skripsi.", dto.CatatanDosen);
        }

        [Fact]
        public async Task T20_CheckIn_ValidThenDuplicate_SecondReturnsConflict()
        {
            using var context = GetInMemoryDbContext();
            context.Dosens.Add(new Dosen { DosenId = 1, Nidn = "051111", NamaDosen = "Dr. Anita", Email = "anita@kampus.ac.id", Prodi = "SI" });
            context.Mahasiswas.Add(new Mahasiswa { MahasiswaId = 1, Nim = "72230001", NamaMahasiswa = "Budi", Email = "b@s.ac.id", Angkatan = 2023, DosenId = 1 });

            var now = DateTime.Now;
            var today = DateOnly.FromDateTime(now);
            var jamMulai = TimeOnly.FromDateTime(now);
            var jamSelesai = jamMulai.AddMinutes(30);
            // Hindari wrap tengah malam jika dijalankan mendekati 23:30
            if (jamSelesai <= jamMulai)
            {
                jamMulai = new TimeOnly(now.Hour, 0);
                jamSelesai = new TimeOnly(23, 59);
            }

            context.JadwalKonsultasis.Add(new JadwalKonsultasi
            {
                JadwalKonsultasiId = 20,
                DosenId = 1,
                Tanggal = today,
                JamMulai = jamMulai,
                JamSelesai = jamSelesai,
                Metode = "TatapMuka",
                Lokasi = "Ruang D201",
                StatusJadwal = "Dipesan"
            });
            context.Konsultasis.Add(new Konsultasi
            {
                KonsultasiId = 20,
                JadwalKonsultasiId = 20,
                MahasiswaId = 1,
                Topik = "Check-in Test",
                Deskripsi = "Uji lokasi",
                StatusKonsultasi = "Disetujui"
            });
            await context.SaveChangesAsync();

            var controller = new KonsultasiController(context);
            var checkInDto = new KonsultasiCheckInDto
            {
                WaktuCheckIn = new DateTimeOffset(now),
                Latitude = -7.7829,
                Longitude = 110.3671,
                AkurasiLokasi = 12.5
            };

            var firstResult = await controller.CheckIn(20, checkInDto);
            var ok = Assert.IsType<OkObjectResult>(firstResult.Result);
            var model = Assert.IsType<KonsultasiReadDto>(ok.Value);
            Assert.NotNull(model.WaktuCheckIn);
            Assert.Equal(-7.7829, model.LatitudeCheckIn);

            var secondResult = await controller.CheckIn(20, checkInDto);
            Assert.IsType<ConflictObjectResult>(secondResult.Result);
        }

        [Fact]
        public async Task CheckIn_InvalidCoordinates_ReturnsBadRequest()
        {
            using var context = GetInMemoryDbContext();
            context.Dosens.Add(new Dosen { DosenId = 1, Nidn = "051111", NamaDosen = "Dr. Anita", Email = "anita@kampus.ac.id", Prodi = "SI" });
            context.Mahasiswas.Add(new Mahasiswa { MahasiswaId = 1, Nim = "72230001", NamaMahasiswa = "Budi", Email = "b@s.ac.id", Angkatan = 2023, DosenId = 1 });
            var today = DateOnly.FromDateTime(DateTime.Now);
            context.JadwalKonsultasis.Add(new JadwalKonsultasi
            {
                JadwalKonsultasiId = 21,
                DosenId = 1,
                Tanggal = today,
                JamMulai = TimeOnly.FromDateTime(DateTime.Now),
                JamSelesai = new TimeOnly(23, 59),
                Metode = "TatapMuka",
                Lokasi = "Ruang D201",
                StatusJadwal = "Dipesan"
            });
            context.Konsultasis.Add(new Konsultasi
            {
                KonsultasiId = 21,
                JadwalKonsultasiId = 21,
                MahasiswaId = 1,
                Topik = "Invalid Lat",
                Deskripsi = "Test",
                StatusKonsultasi = "Disetujui"
            });
            await context.SaveChangesAsync();

            var controller = new KonsultasiController(context);
            var result = await controller.CheckIn(21, new KonsultasiCheckInDto
            {
                WaktuCheckIn = DateTimeOffset.Now,
                Latitude = 120.0, // Tidak valid (> 90)
                Longitude = 110.3671,
                AkurasiLokasi = 10
            });

            Assert.IsType<BadRequestObjectResult>(result.Result);
        }
    }
}
