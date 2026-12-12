using System.ComponentModel.DataAnnotations;

namespace AcademicApi.DTOs
{
    public class JadwalKonsultasiCreateUpdateDto
    {
        [Required(ErrorMessage = "Dosen wajib dipilih.")]
        public int DosenId { get; set; }

        [Required(ErrorMessage = "Tanggal wajib diisi.")]
        public DateOnly Tanggal { get; set; }

        [Required(ErrorMessage = "Jam mulai wajib diisi.")]
        public TimeOnly JamMulai { get; set; }

        [Required(ErrorMessage = "Jam selesai wajib diisi.")]
        public TimeOnly JamSelesai { get; set; }

        [Required(ErrorMessage = "Metode wajib diisi.")]
        [MaxLength(20)]
        public string Metode { get; set; } = "TatapMuka";

        [Required(ErrorMessage = "Lokasi atau tautan wajib diisi.")]
        [MaxLength(200, ErrorMessage = "Lokasi maksimal 200 karakter.")]
        public string Lokasi { get; set; } = string.Empty;

        [MaxLength(300, ErrorMessage = "Keterangan maksimal 300 karakter.")]
        public string? Keterangan { get; set; }

        [MaxLength(20)]
        public string? StatusJadwal { get; set; }
    }

    public class JadwalKonsultasiReadDto
    {
        public int JadwalKonsultasiId { get; set; }
        public int DosenId { get; set; }
        public string NamaDosen { get; set; } = string.Empty;
        public string ProdiDosen { get; set; } = string.Empty;
        public DateOnly Tanggal { get; set; }
        public TimeOnly JamMulai { get; set; }
        public TimeOnly JamSelesai { get; set; }
        public string Metode { get; set; } = string.Empty;
        public string Lokasi { get; set; } = string.Empty;
        public string? Keterangan { get; set; }
        public string StatusJadwal { get; set; } = string.Empty;
        public bool SudahMemilikiKonsultasi { get; set; }
    }
}
