using AcademicApi.Data;
using AcademicApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Register DbContext
builder.Services.AddDbContext<AcademicDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Routing agar URL di Swagger & API otomatis lowercase (/api/dosen & /api/mahasiswa)
builder.Services.AddRouting(options => options.LowercaseUrls = true);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Sistem Perwalian & Informasi Akademik API",
        Version = "v2",
        Description = "Layanan REST API CRUD Mahasiswa, Dosen, Jadwal Konsultasi, Konsultasi Perwalian, dan Geolocation Check-in — Project Akhir Semester Pemrograman Mobile 2026.\n\n" +
                      "**Nama:** Yohanes Hilapok | **NIM:** 72230670 | **Prodi:** Sistem Informasi",
        Contact = new OpenApiContact
        {
            Name = "Yohanes Hilapok (72230670)",
            Email = "yohaneshilpaok0@gmail.com"
        }
    });
});

// Terapkan CORS agar Blazor Hybrid / HttpClient bisa mengakses API
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Jalankan Migration otomatis saat aplikasi dimulai
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
    db.Database.Migrate();

    // Seed jadwal konsultasi awal jika tabel masih kosong (menggunakan tanggal dinamis mendatang)
    if (!db.JadwalKonsultasis.Any() && db.Dosens.Any())
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var tomorrow = today.AddDays(1);
        var dayAfter = today.AddDays(2);

        db.JadwalKonsultasis.AddRange(
            new JadwalKonsultasi
            {
                DosenId = 1,
                Tanggal = tomorrow,
                JamMulai = new TimeOnly(9, 0),
                JamSelesai = new TimeOnly(10, 0),
                Metode = MetodeKonsultasiConstants.TatapMuka,
                Lokasi = "Ruang Dosen SI - Gedung D Lt. 2",
                Keterangan = "Konsultasi KRS dan rencana studi semester depan.",
                StatusJadwal = StatusJadwalConstants.Tersedia
            },
            new JadwalKonsultasi
            {
                DosenId = 1,
                Tanggal = dayAfter,
                JamMulai = new TimeOnly(13, 0),
                JamSelesai = new TimeOnly(14, 0),
                Metode = MetodeKonsultasiConstants.Online,
                Lokasi = "https://meet.google.com/si-perwalian-anita",
                Keterangan = "Sesi konsultasi online via Google Meet.",
                StatusJadwal = StatusJadwalConstants.Tersedia
            },
            new JadwalKonsultasi
            {
                DosenId = 2,
                Tanggal = tomorrow,
                JamMulai = new TimeOnly(10, 30),
                JamSelesai = new TimeOnly(11, 30),
                Metode = MetodeKonsultasiConstants.TatapMuka,
                Lokasi = "Ruang Dosen IF - Gedung C Lt. 3",
                Keterangan = "Diskusi kemajuan akademik dan tugas akhir.",
                StatusJadwal = StatusJadwalConstants.Tersedia
            },
            new JadwalKonsultasi
            {
                DosenId = 3,
                Tanggal = dayAfter,
                JamMulai = new TimeOnly(14, 0),
                JamSelesai = new TimeOnly(15, 0),
                Metode = MetodeKonsultasiConstants.TatapMuka,
                Lokasi = "Ruang Perwalian 304",
                Keterangan = "Evaluasi IPK dan pemilihan mata kuliah pilihan.",
                StatusJadwal = StatusJadwalConstants.Tersedia
            }
        );
        db.SaveChanges();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();