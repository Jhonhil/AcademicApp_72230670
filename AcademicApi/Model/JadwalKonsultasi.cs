using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AcademicApi.Models
{
    public static class StatusJadwalConstants
    {
        public const string Tersedia = "Tersedia";
        public const string Dipesan = "Dipesan";
        public const string Dibatalkan = "Dibatalkan";
    }

    public static class MetodeKonsultasiConstants
    {
        public const string TatapMuka = "TatapMuka";
        public const string Online = "Online";
    }

    public class JadwalKonsultasi
    {
        [Key]
        public int JadwalKonsultasiId { get; set; }

        [Required]
        public int DosenId { get; set; }

        [ForeignKey(nameof(DosenId))]
        public Dosen? Dosen { get; set; }

        [Required]
        public DateOnly Tanggal { get; set; }

        [Required]
        public TimeOnly JamMulai { get; set; }

        [Required]
        public TimeOnly JamSelesai { get; set; }

        [Required]
        [MaxLength(20)]
        public string Metode { get; set; } = MetodeKonsultasiConstants.TatapMuka;

        [Required]
        [MaxLength(200)]
        public string Lokasi { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Keterangan { get; set; }

        [Required]
        [MaxLength(20)]
        public string StatusJadwal { get; set; } = StatusJadwalConstants.Tersedia;

        public ICollection<Konsultasi> DaftarKonsultasi { get; set; } = new List<Konsultasi>();
    }
}
