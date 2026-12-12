using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AcademicApi.Models
{
    public static class StatusKonsultasiConstants
    {
        public const string Diajukan = "Diajukan";
        public const string Disetujui = "Disetujui";
        public const string Ditolak = "Ditolak";
        public const string Selesai = "Selesai";
        public const string Dibatalkan = "Dibatalkan";
    }

    public class Konsultasi
    {
        [Key]
        public int KonsultasiId { get; set; }

        [Required]
        public int JadwalKonsultasiId { get; set; }

        [ForeignKey(nameof(JadwalKonsultasiId))]
        public JadwalKonsultasi? JadwalKonsultasi { get; set; }

        [Required]
        public int MahasiswaId { get; set; }

        [ForeignKey(nameof(MahasiswaId))]
        public Mahasiswa? Mahasiswa { get; set; }

        [Required]
        [MaxLength(150)]
        public string Topik { get; set; } = string.Empty;

        [Required]
        [MaxLength(1000)]
        public string Deskripsi { get; set; } = string.Empty;

        [Required]
        public DateTime TanggalPengajuan { get; set; } = DateTime.Now;

        [Required]
        [MaxLength(20)]
        public string StatusKonsultasi { get; set; } = StatusKonsultasiConstants.Diajukan;

        [MaxLength(500)]
        public string? AlasanPenolakan { get; set; }

        [MaxLength(2000)]
        public string? CatatanDosen { get; set; }

        public DateTime? WaktuCheckIn { get; set; }

        public double? LatitudeCheckIn { get; set; }

        public double? LongitudeCheckIn { get; set; }

        public double? AkurasiLokasi { get; set; }
    }
}
