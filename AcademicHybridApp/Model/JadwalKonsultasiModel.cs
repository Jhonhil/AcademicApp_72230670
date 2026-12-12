using System.ComponentModel.DataAnnotations;

namespace AcademicHybridApp.Models
{
    public class JadwalKonsultasiModel
    {
        public int JadwalKonsultasiId { get; set; }
        public int DosenId { get; set; }
        public string NamaDosen { get; set; } = string.Empty;
        public string ProdiDosen { get; set; } = string.Empty;
        public DateOnly Tanggal { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        public TimeOnly JamMulai { get; set; } = new TimeOnly(9, 0);
        public TimeOnly JamSelesai { get; set; } = new TimeOnly(10, 0);
        public string Metode { get; set; } = "TatapMuka";
        public string Lokasi { get; set; } = string.Empty;
        public string? Keterangan { get; set; }
        public string StatusJadwal { get; set; } = "Tersedia";
        public bool SudahMemilikiKonsultasi { get; set; }

        public string TanggalFormatted => Tanggal.ToString("dddd, dd MMM yyyy");
        public string RentangJam => $"{JamMulai:HH:mm} - {JamSelesai:HH:mm}";
    }

    public class JadwalKonsultasiFormModel
    {
        public int DosenId { get; set; }

        [Required(ErrorMessage = "Tanggal jadwal wajib diisi.")]
        public DateOnly Tanggal { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        [Required(ErrorMessage = "Jam mulai wajib diisi.")]
        public TimeOnly JamMulai { get; set; } = new TimeOnly(9, 0);

        [Required(ErrorMessage = "Jam selesai wajib diisi.")]
        public TimeOnly JamSelesai { get; set; } = new TimeOnly(10, 0);

        [Required(ErrorMessage = "Metode konsultasi wajib dipilih.")]
        public string Metode { get; set; } = "TatapMuka";

        [Required(ErrorMessage = "Lokasi atau tautan wajib diisi.")]
        [StringLength(200, ErrorMessage = "Lokasi maksimal 200 karakter.")]
        public string Lokasi { get; set; } = string.Empty;

        [StringLength(300, ErrorMessage = "Keterangan maksimal 300 karakter.")]
        public string? Keterangan { get; set; }

        public string StatusJadwal { get; set; } = "Tersedia";
    }
}
