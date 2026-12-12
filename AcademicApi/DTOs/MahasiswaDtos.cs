using System.ComponentModel.DataAnnotations;

namespace AcademicApi.DTOs
{
    public class MahasiswaCreateUpdateDto
    {
        [Required(ErrorMessage = "NIM wajib diisi.")]
        [MaxLength(20, ErrorMessage = "NIM maksimal 20 karakter.")]
        public string Nim { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nama mahasiswa wajib diisi.")]
        [MaxLength(100, ErrorMessage = "Nama mahasiswa maksimal 100 karakter.")]
        public string NamaMahasiswa { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email wajib diisi.")]
        [EmailAddress(ErrorMessage = "Format email tidak valid.")]
        [MaxLength(100, ErrorMessage = "Email maksimal 100 karakter.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Angkatan wajib diisi.")]
        [Range(2020, 2026, ErrorMessage = "Angkatan harus berada antara 2020 hingga 2026.")]
        public int Angkatan { get; set; }

        [Required(ErrorMessage = "Dosen wali wajib dipilih.")]
        [Range(1, int.MaxValue, ErrorMessage = "DosenId harus merujuk ke dosen yang valid.")]
        public int DosenId { get; set; }
    }

    public class MahasiswaReadDto
    {
        public int MahasiswaId { get; set; }
        public string Nim { get; set; } = string.Empty;
        public string NamaMahasiswa { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int Angkatan { get; set; }
        public int DosenId { get; set; }
        public string NamaDosenWali { get; set; } = string.Empty;
    }
}
