using System.ComponentModel.DataAnnotations;

namespace AcademicApi.DTOs
{
    public class KonsultasiCreateDto
    {
        [Required(ErrorMessage = "Jadwal konsultasi wajib dipilih.")]
        public int JadwalKonsultasiId { get; set; }

        [Required(ErrorMessage = "Mahasiswa wajib diisi.")]
        public int MahasiswaId { get; set; }

        [Required(ErrorMessage = "Topik wajib diisi.")]
        [MaxLength(150, ErrorMessage = "Topik maksimal 150 karakter.")]
        public string Topik { get; set; } = string.Empty;

        [Required(ErrorMessage = "Deskripsi permasalahan wajib diisi.")]
        [MaxLength(1000, ErrorMessage = "Deskripsi maksimal 1.000 karakter.")]
        public string Deskripsi { get; set; } = string.Empty;
    }

    public class KonsultasiUpdateDto
    {
        [Required(ErrorMessage = "Topik wajib diisi.")]
        [MaxLength(150, ErrorMessage = "Topik maksimal 150 karakter.")]
        public string Topik { get; set; } = string.Empty;

        [Required(ErrorMessage = "Deskripsi permasalahan wajib diisi.")]
        [MaxLength(1000, ErrorMessage = "Deskripsi maksimal 1.000 karakter.")]
        public string Deskripsi { get; set; } = string.Empty;
    }

    public class KonsultasiSetujuiDto
    {
        public int? DosenId { get; set; }
    }

    public class KonsultasiTolakDto
    {
        public int? DosenId { get; set; }

        [Required(ErrorMessage = "Alasan penolakan wajib diisi.")]
        [MaxLength(500, ErrorMessage = "Alasan penolakan maksimal 500 karakter.")]
        public string AlasanPenolakan { get; set; } = string.Empty;
    }

    public class KonsultasiSelesaikanDto
    {
        public int? DosenId { get; set; }

        [Required(ErrorMessage = "Catatan hasil konsultasi wajib diisi.")]
        [MaxLength(2000, ErrorMessage = "Catatan dosen maksimal 2.000 karakter.")]
        public string CatatanDosen { get; set; } = string.Empty;
    }

    public class KonsultasiBatalkanDto
    {
        public int? MahasiswaId { get; set; }
        public int? DosenId { get; set; }
    }

    public class KonsultasiCheckInDto
    {
        public DateTimeOffset? WaktuCheckIn { get; set; }

        [Required(ErrorMessage = "Latitude wajib diisi.")]
        [Range(-90, 90, ErrorMessage = "Latitude harus berada antara -90 dan 90.")]
        public double Latitude { get; set; }

        [Required(ErrorMessage = "Longitude wajib diisi.")]
        [Range(-180, 180, ErrorMessage = "Longitude harus berada antara -180 dan 180.")]
        public double Longitude { get; set; }

        public double? AkurasiLokasi { get; set; }
    }

    public class KonsultasiReadDto
    {
        public int KonsultasiId { get; set; }
        public int JadwalKonsultasiId { get; set; }
        public int MahasiswaId { get; set; }
        public string NimMahasiswa { get; set; } = string.Empty;
        public string NamaMahasiswa { get; set; } = string.Empty;
        public string EmailMahasiswa { get; set; } = string.Empty;
        public int AngkatanMahasiswa { get; set; }
        public int DosenId { get; set; }
        public string NamaDosen { get; set; } = string.Empty;
        public DateOnly Tanggal { get; set; }
        public TimeOnly JamMulai { get; set; }
        public TimeOnly JamSelesai { get; set; }
        public string Metode { get; set; } = string.Empty;
        public string Lokasi { get; set; } = string.Empty;
        public string? KeteranganJadwal { get; set; }
        public string Topik { get; set; } = string.Empty;
        public string Deskripsi { get; set; } = string.Empty;
        public DateTime TanggalPengajuan { get; set; }
        public string StatusKonsultasi { get; set; } = string.Empty;
        public string? AlasanPenolakan { get; set; }
        public string? CatatanDosen { get; set; }
        public DateTime? WaktuCheckIn { get; set; }
        public double? LatitudeCheckIn { get; set; }
        public double? LongitudeCheckIn { get; set; }
        public double? AkurasiLokasi { get; set; }
    }
}
